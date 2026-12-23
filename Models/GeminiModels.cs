using System.Text.Json.Serialization;

namespace MoveGame.Models;

public class GeminiPart
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = "";
}

public class GeminiContent
{
    [JsonPropertyName("role")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string Role { get; set; }

    [JsonPropertyName("parts")]
    public List<GeminiPart> Parts { get; set; } = new List<GeminiPart>();
}

public class GeminiRequest
{
    [JsonPropertyName("systemInstruction")]
    public GeminiContent SystemInstruction { get; set; } = new GeminiContent();

    [JsonPropertyName("contents")]
    public List<GeminiContent> Contents { get; set; } = new List<GeminiContent>();
}
