namespace MoveGame.Models;

// The help bot shows no written messages of its own: on failure it shows one of these codes,
// or the error code that the model API returned.
public static class HelpErrors
{
    public const string NotConfigured = "gemini_not_configured";
    public const string Unreachable = "gemini_unreachable";
    public const string Timeout = "gemini_timeout";
    public const string BadUrl = "gemini_bad_url";
    public const string BadResponse = "gemini_bad_response";
    public const string EmptyAnswer = "gemini_empty_answer";
    public const string QuestionEmpty = "question_empty";
    public const string QuestionTooLong = "question_too_long";
}
