namespace MoveGame.Models;

// The help bot shows no written messages of its own: on failure it shows one of these codes,
// or the error code that the model API returned.
public static class HelpErrors
{
    public const string NotConfigured = "llm_not_configured";
    public const string Unreachable = "llm_unreachable";
    public const string EmptyAnswer = "llm_empty_answer";
    public const string QuestionEmpty = "question_empty";
    public const string QuestionTooLong = "question_too_long";
}
