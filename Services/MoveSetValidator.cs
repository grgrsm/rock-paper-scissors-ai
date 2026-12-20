namespace MoveGame.Services;

public class MoveSetValidator
{
    private readonly AppSettings _settings;

    public MoveSetValidator(AppSettings settings)
    {
        _settings = settings;
    }

    public string Validate(List<string> moves)
    {
        string countError = ValidateCount(moves);
        if (countError != "")
        {
            return countError;
        }
        return ValidateNames(moves);
    }

    private string ValidateCount(List<string> moves)
    {
        if (moves == null || moves.Count < _settings.MinMoves)
        {
            return "At least " + _settings.MinMoves + " moves are required.";
        }
        if (moves.Count % 2 == 0)
        {
            return "The number of moves must be odd.";
        }
        if (moves.Count > _settings.MaxMoves)
        {
            return "No more than " + _settings.MaxMoves + " moves are allowed.";
        }
        return "";
    }

    private string ValidateNames(List<string> moves)
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string name in moves)
        {
            string nameError = ValidateName(name);
            if (nameError != "")
            {
                return nameError;
            }
            if (!seen.Add(name))
            {
                return "Move names must be unique: \"" + name + "\" is used twice.";
            }
        }
        return "";
    }

    private string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Move names cannot be empty.";
        }
        if (name != name.Trim())
        {
            return "Move names cannot start or end with spaces.";
        }
        if (name.Length > _settings.MaxNameLength)
        {
            return "Move names can have at most " + _settings.MaxNameLength + " characters.";
        }
        return "";
    }
}
