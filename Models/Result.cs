namespace MoveGame.Models;

// Small result object: either an error message or a value.
public class Result<T>
{
    public string Error { get; set; } = "";
    public T Value { get; set; }

    public static Result<T> Fail(string error)
    {
        return new Result<T> { Error = error };
    }

    public static Result<T> Success(T value)
    {
        return new Result<T> { Value = value };
    }
}
