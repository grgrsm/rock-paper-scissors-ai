using System.Collections;

namespace MoveGame.Services;

// Last line of defence for the help bot: the model never receives the API key or any server
// setting, but if an answer still contains the value of an environment variable it is masked.
public class SecretGuard
{
    private const string Mask = "[hidden]";

    private readonly List<string> _secrets = new List<string>();
    private readonly int _minLength;

    public SecretGuard(AppSettings settings)
    {
        _minLength = settings.SecretMinLength;

        AddSecret(settings.GeminiApiKey);
        foreach (DictionaryEntry variable in Environment.GetEnvironmentVariables())
        {
            AddSecret(variable.Value as string);
        }
    }

    public string Redact(string text)
    {
        foreach (string secret in _secrets)
        {
            text = text.Replace(secret, Mask, StringComparison.Ordinal);
        }
        return text;
    }

    private void AddSecret(string value)
    {
        if (!string.IsNullOrEmpty(value) && value.Length >= _minLength && !_secrets.Contains(value))
        {
            _secrets.Add(value);
        }
    }
}
