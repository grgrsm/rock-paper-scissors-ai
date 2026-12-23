namespace MoveGame.Services;

// Every tunable value lives in appsettings.json and can be overridden by an environment variable
// with the same name (for example in the Render dashboard).
public class AppSettings
{
    public int MinMoves { get; set; }
    public int MaxMoves { get; set; }
    public int MaxNameLength { get; set; }
    public int GeneratedNameMinLength { get; set; }
    public int MaxQuestionLength { get; set; }
    public int KeyBytes { get; set; }
    public int SecretMinLength { get; set; }

    public string NameApiUrl { get; set; } = "";
    public int NameApiAttempts { get; set; }
    public int NameApiTimeoutSeconds { get; set; }

    public string GeminiApiKey { get; set; } = "";
    public string GeminiBaseUrl { get; set; } = "";
    public string GeminiModel { get; set; } = "";
    public int GeminiTimeoutSeconds { get; set; }

    public static AppSettings Load(IConfiguration configuration)
    {
        AppSettings settings = new AppSettings();
        settings.MinMoves = ReadInt(configuration, "MIN_MOVES");
        settings.MaxMoves = ReadInt(configuration, "MAX_MOVES");
        settings.MaxNameLength = ReadInt(configuration, "MAX_NAME_LENGTH");
        settings.GeneratedNameMinLength = ReadInt(configuration, "GENERATED_NAME_MIN_LENGTH");
        settings.MaxQuestionLength = ReadInt(configuration, "MAX_QUESTION_LENGTH");
        settings.KeyBytes = ReadInt(configuration, "KEY_BYTES");
        settings.SecretMinLength = ReadInt(configuration, "SECRET_MIN_LENGTH");

        settings.NameApiUrl = configuration["NAME_API_URL"];
        settings.NameApiAttempts = ReadInt(configuration, "NAME_API_ATTEMPTS");
        settings.NameApiTimeoutSeconds = ReadInt(configuration, "NAME_API_TIMEOUT_SECONDS");

        settings.GeminiApiKey = (configuration["GEMINI_API_KEY"] ?? "").Trim();
        settings.GeminiBaseUrl = configuration["GEMINI_BASE_URL"].Trim();
        settings.GeminiModel = configuration["GEMINI_MODEL"].Trim();
        settings.GeminiTimeoutSeconds = ReadInt(configuration, "GEMINI_TIMEOUT_SECONDS");
        return settings;
    }

    private static int ReadInt(IConfiguration configuration, string key)
    {
        return int.Parse(configuration[key]);
    }
}
