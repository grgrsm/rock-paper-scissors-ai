using System.Text.Json;

namespace MoveGame.Services;

// This file fetches a JSON with synonyms for beautiful 
public class MoveNameGenerator
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AppSettings _settings;
    private readonly ILogger<MoveNameGenerator> _logger;

    public MoveNameGenerator(
        IHttpClientFactory httpClientFactory,
        AppSettings settings,
        ILogger<MoveNameGenerator> logger)
    {
        _httpClientFactory = httpClientFactory;
        _settings = settings;
        _logger = logger;
    }

    public async Task<string> CreateNameAsync(List<string> existingNames)
    {
        HashSet<string> used = new HashSet<string>(existingNames, StringComparer.OrdinalIgnoreCase);

        for (int attempt = 0; attempt < _settings.NameApiAttempts; attempt++)
        {
            List<string> available = await GetAvailableNamesAsync(used);
            if (available.Count > 0)
            {
                return available[Random.Shared.Next(available.Count)];
            }
        }
        return "";
    }

    private async Task<List<string>> GetAvailableNamesAsync(HashSet<string> used)
    {
        List<string> available = new List<string>();
        try
        {
            List<string> words = await FetchWordsAsync();
            foreach (string word in words)
            {
                if (IsValidName(word) && !used.Contains(word))
                {
                    available.Add(word);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not get names from the name API.");
        }
        return available;
    }

    private async Task<List<string>> FetchWordsAsync()
    {
        HttpClient client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(_settings.NameApiTimeoutSeconds);
        string json = await client.GetStringAsync(_settings.NameApiUrl);

        List<string> words = new List<string>();
        using JsonDocument document = JsonDocument.Parse(json);
        foreach (JsonElement item in document.RootElement.EnumerateArray())
        {
            string word = item.GetProperty("word").GetString();
            if (!string.IsNullOrEmpty(word))
            {
                words.Add(char.ToUpperInvariant(word[0]) + word.Substring(1));
            }
        }
        return words;
    }

    private bool IsValidName(string name)
    {
        if (name.Length < _settings.GeneratedNameMinLength || name.Length > _settings.MaxNameLength)
        {
            return false;
        }
        foreach (char letter in name)
        {
            if (!char.IsLetter(letter))
            {
                return false;
            }
        }
        return true;
    }
}
