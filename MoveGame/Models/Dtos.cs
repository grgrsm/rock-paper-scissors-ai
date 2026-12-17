namespace MoveGame.Models;

public class ErrorResponse
{
    public string Error { get; set; } = "";
}

public class StartRequest
{
    public List<string> Moves { get; set; } = new List<string>();
}

public class StartResponse
{
    public string Commitment { get; set; } = "";
    public string Token { get; set; } = "";
}

public class PlayRequest
{
    public string Token { get; set; } = "";
    public List<string> Moves { get; set; } = new List<string>();
    public string PlayerMove { get; set; } = "";
}

public class PlayResponse
{
    public string PlayerMove { get; set; } = "";
    public string ComputerMove { get; set; } = "";
    public string Outcome { get; set; } = "";
    public string Key { get; set; } = "";
    public string Message { get; set; } = "";
    public string Hmac { get; set; } = "";
}

public class NameRequest
{
    public List<string> ExistingNames { get; set; } = new List<string>();
}

public class NameResponse
{
    public string Name { get; set; } = "";
}

public class AskRequest
{
    public string Question { get; set; } = "";
    public List<string> Moves { get; set; } = new List<string>();
}

public class AskResponse
{
    public string Answer { get; set; } = "";
    public string Source { get; set; } = "";
}

public class RoundSecret
{
    public string ComputerMove { get; set; } = "";
    public string KeyHex { get; set; } = "";
}
