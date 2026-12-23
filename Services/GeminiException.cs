namespace MoveGame.Services;

public class GeminiException : Exception
{
    public int StatusCode { get; set; }
    public string Code { get; set; } = "";

    public GeminiException(int statusCode, string code, string details) : base(details)
    {
        StatusCode = statusCode;
        Code = code;
    }
}
