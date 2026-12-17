using System.Text.Json;

namespace MoveGame.Services;

// This file fetches a JSON with synonyms for beautiful 
public class MoveNameGenerator
{
    private const string DefaultUrl = "https://api.datamuse.com/words?ml=beautiful&max=500";
    private const int MaxAttempts = 3;

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<MoveNameGenerator> _logger;

    public MoveNameGenerator(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<MoveNameGenerator> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<string> CreateNameAsync(List<string> existingNames)
    {
        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            try
            {
                List<string> candidates = await FetchCandidatesAsync();

                List<string> available = new List<string>();
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (IsValidName(candidates[i]) && !IsUsed(existingNames, candidates[i]))
                    {
                        available.Add(candidates[i]);
                    }
                }

                if (available.Count > 0)
                {
                    return available[Random.Shared.Next(available.Count)];
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not get names from the name API (attempt {Attempt}).", attempt + 1);
            }
        }
        return "";
    }

    private async Task<List<string>> FetchCandidatesAsync()
    {
        string url = _configuration["NAME_API_URL"];
        if (string.IsNullOrWhiteSpace(url))
        {
            url = DefaultUrl;
        }

        HttpClient client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(5);
        string json = await client.GetStringAsync(url);

        List<string> names = new List<string>();
        using JsonDocument document = JsonDocument.Parse(json);
        foreach (JsonElement item in document.RootElement.EnumerateArray())
        {
            string word = item.GetProperty("word").GetString();
            if (!string.IsNullOrEmpty(word))
            {
                names.Add(Capitalize(word));
            }
        }
        return names;
    }

    private string Capitalize(string word)
    {
        return char.ToUpperInvariant(word[0]) + word.Substring(1);
    }

    private bool IsValidName(string name)
    {
        if (name.Length < 3 || name.Length > MoveSetValidator.MaxNameLength)
        {
            return false;
        }
        for (int i = 0; i < name.Length; i++)
        {
            if (!char.IsLetter(name[i]))
            {
                return false;
            }
        }
        return true;
    }

    private bool IsUsed(List<string> existingNames, string name)
    {
        for (int i = 0; i < existingNames.Count; i++)
        {
            if (string.Equals(existingNames[i], name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}
