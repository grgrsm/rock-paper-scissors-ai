using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using MoveGame.Models;

namespace MoveGame.Services;

public class HelpBotService
{
    private const string PromptFolder = "Resources";
    private const string PromptFile = "HelpPrompt.txt";
    private const string FactsPlaceholder = "{facts}";
    private const string ErrorField = "error";
    private static readonly string[] ErrorCodeFields = new string[] { "code", "type", "status" };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AppSettings _settings;
    private readonly GameRules _rules;
    private readonly SecretGuard _secretGuard;
    private readonly string _promptTemplate;

    public HelpBotService(
        IHttpClientFactory httpClientFactory,
        AppSettings settings,
        GameRules rules,
        SecretGuard secretGuard)
    {
        _httpClientFactory = httpClientFactory;
        _settings = settings;
        _rules = rules;
        _secretGuard = secretGuard;
        _promptTemplate = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, PromptFolder, PromptFile));
    }

    public bool IsConfigured()
    {
        return !string.IsNullOrWhiteSpace(_settings.LlmApiKey);
    }

    // Throws LlmException if the model API answers with an error.
    public async Task<string> AskAsync(string question, List<string> moves)
    {
        HttpRequestMessage request = BuildRequest(question, moves);

        HttpClient client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(_settings.LlmTimeoutSeconds);

        HttpResponseMessage response = await client.SendAsync(request);
        string body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            int status = (int)response.StatusCode;
            throw new LlmException(status, ReadErrorCode(body, status), body);
        }
        return _secretGuard.Redact(ReadAnswer(body));
    }

    private HttpRequestMessage BuildRequest(string question, List<string> moves)
    {
        ChatRequest body = new ChatRequest();
        body.Model = _settings.LlmModel;
        body.Messages.Add(new ChatMessage { Role = "system", Content = BuildSystemPrompt(moves) });
        body.Messages.Add(new ChatMessage { Role = "user", Content = question });

        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, _settings.LlmBaseUrl.TrimEnd('/') + "/chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.LlmApiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        return request;
    }

    private string ReadAnswer(string responseText)
    {
        using JsonDocument document = JsonDocument.Parse(responseText);
        JsonElement message = document.RootElement.GetProperty("choices")[0].GetProperty("message");
        string answer = message.GetProperty("content").GetString();
        if (string.IsNullOrWhiteSpace(answer))
        {
            throw new LlmException(StatusCodes.Status502BadGateway, HelpErrors.EmptyAnswer, responseText);
        }
        return answer.Trim();
    }

    // OpenAI: { "error": { "code": "...", "type": "..." } }. Gemini: { "error": { "status": "..." } }, sometimes inside an array.
    private string ReadErrorCode(string body, int statusCode)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(body);
            JsonElement root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0)
            {
                root = root[0];
            }
            foreach (JsonProperty property in root.EnumerateObject())
            {
                if (property.Name == ErrorField)
                {
                    string code = FindFirstString(property.Value, ErrorCodeFields);
                    if (code != "")
                    {
                        return code;
                    }
                }
            }
        }
        catch (JsonException)
        {
        }
        catch (InvalidOperationException)
        {
        }
        return statusCode.ToString();
    }

    private string FindFirstString(JsonElement element, string[] names)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return "";
        }
        foreach (string name in names)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (property.Name == name && property.Value.ValueKind == JsonValueKind.String)
                {
                    return property.Value.GetString();
                }
            }
        }
        return "";
    }

    private string BuildSystemPrompt(List<string> moves)
    {
        return _promptTemplate.Replace(FactsPlaceholder, BuildFacts(moves));
    }

    private string BuildFacts(List<string> moves)
    {
        List<MoveRelation> relations = new List<MoveRelation>();
        for (int i = 0; i < moves.Count; i++)
        {
            MoveRelation relation = new MoveRelation();
            relation.Move = moves[i];
            relation.Beats = NamesAt(_rules.GetBeatenMoves(i, moves.Count), moves);
            relation.LosesTo = NamesAt(_rules.GetMovesBeating(i, moves.Count), moves);
            relations.Add(relation);
        }
        return JsonSerializer.Serialize(relations);
    }

    private List<string> NamesAt(List<int> indexes, List<string> moves)
    {
        List<string> names = new List<string>();
        foreach (int index in indexes)
        {
            names.Add(moves[index]);
        }
        return names;
    }
}
