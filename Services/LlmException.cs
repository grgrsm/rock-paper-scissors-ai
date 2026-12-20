namespace MoveGame.Services;

public class LlmException : Exception
{
    public int StatusCode { get; set; }
    public string Code { get; set; } = "";

    public LlmException(int statusCode, string code, string details) : base(details)
    {
        StatusCode = statusCode;
        Code = code;
    }
}
