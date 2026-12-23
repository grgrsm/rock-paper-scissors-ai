using System.Text;
using System.Text.Json;
using MoveGame.Models;

namespace MoveGame.Services;

public class HelpBotService
{
    private const string PromptFolder = "Resources";
    private const string PromptFile = "HelpPrompt.txt";
    private const string FactsPlaceholder = "{facts}";
    private const string ApiKeyHeader = "x-goog-api-key";
    private const string GenerateAction = ":generateContent";
    private const string UserRole = "user";
    private const string ErrorField = "error";
    private static readonly string[] ErrorCodeFields = new string[] { "status" };
    private static readonly string[] TextFields = new string[] { "text" };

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
        return !string.IsNullOrWhiteSpace(_settings.GeminiApiKey);
    }

    // Throws GeminiException if the Gemini API answers with an error.
    public async Task<string> AskAsync(string question, List<string> moves)
    {
        if (!Uri.IsWellFormedUriString(_settings.GeminiBaseUrl, UriKind.Absolute))
        {
            throw new GeminiException(StatusCodes.Status500InternalServerError, HelpErrors.BadUrl, _settings.GeminiBaseUrl);
        }
        HttpRequestMessage request = BuildRequest(question, moves);

        HttpClient client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(_settings.GeminiTimeoutSeconds);

        HttpResponseMessage response = await client.SendAsync(request);
        string body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            int status = (int)response.StatusCode;
            throw new GeminiException(status, ReadErrorCode(body, status), body);
        }
        return _secretGuard.Redact(ReadAnswer(body));
    }

    private HttpRequestMessage BuildRequest(string question, List<string> moves)
    {
        GeminiRequest body = new GeminiRequest();
        body.SystemInstruction.Parts.Add(new GeminiPart { Text = BuildSystemPrompt(moves) });

        GeminiContent userMessage = new GeminiContent { Role = UserRole };
        userMessage.Parts.Add(new GeminiPart { Text = question });
        body.Contents.Add(userMessage);

        string url = _settings.GeminiBaseUrl.TrimEnd('/') + "/models/" + Uri.EscapeDataString(_settings.GeminiModel) + GenerateAction;
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add(ApiKeyHeader, _settings.GeminiApiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        return request;
    }

    // The answer is in candidates[0].content.parts[].text. A blocked prompt or reply has no such parts.
    private string ReadAnswer(string responseText)
    {
        using JsonDocument document = JsonDocument.Parse(responseText);
        string answer = "";
        try
        {
            JsonElement parts = document.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts");
            answer = JoinTexts(parts);
        }
        catch (KeyNotFoundException)
        {
            // No candidates or no content: handled as an empty answer below.
        }
        catch (IndexOutOfRangeException)
        {
            // An empty candidates list: handled as an empty answer below.
        }

        if (string.IsNullOrWhiteSpace(answer))
        {
            throw new GeminiException(StatusCodes.Status502BadGateway, HelpErrors.EmptyAnswer, responseText);
        }
        return answer.Trim();
    }

    private string JoinTexts(JsonElement parts)
    {
        StringBuilder text = new StringBuilder();
        foreach (JsonElement part in parts.EnumerateArray())
        {
            text.Append(FindFirstString(part, TextFields));
        }
        return text.ToString();
    }

    // Gemini describes its errors as { "error": { "code": 429, "status": "RESOURCE_EXHAUSTED" } }.
    private string ReadErrorCode(string body, int statusCode)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(body);
            foreach (JsonProperty property in document.RootElement.EnumerateObject())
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
            // Not JSON: fall back to the status code.
        }
        catch (InvalidOperationException)
        {
            // JSON, but not an object: fall back to the status code.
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

    // The rules are sent as data (JSON), in game order, not as written sentences.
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
