namespace MoveGame.Services;

public class MoveSetValidator
{
    public const int MaxMoves = 25;
    public const int MaxNameLength = 24;

    public string Validate(List<string> moves)
    {
        if (moves == null || moves.Count < 3)
        {
            return "At least 3 moves are required.";
        }
        if (moves.Count % 2 == 0)
        {
            return "The number of moves must be odd.";
        }
        if (moves.Count > MaxMoves)
        {
            return "No more than " + MaxMoves + " moves are allowed.";
        }

        for (int i = 0; i < moves.Count; i++)
        {
            string name = moves[i];
            if (string.IsNullOrWhiteSpace(name))
            {
                return "Move names cannot be empty.";
            }
            if (name != name.Trim())
            {
                return "Move names cannot start or end with spaces.";
            }
            if (name.Length > MaxNameLength)
            {
                return "Move names can have at most " + MaxNameLength + " characters.";
            }
            for (int j = 0; j < i; j++)
            {
                if (string.Equals(moves[j], name, StringComparison.OrdinalIgnoreCase))
                {
                    return "Move names must be unique: \"" + name + "\" is used twice.";
                }
            }
        }
        return "";
    }
}
