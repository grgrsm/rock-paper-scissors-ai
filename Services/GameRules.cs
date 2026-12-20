namespace MoveGame.Services;

// 3 outcomes (states) of the round
public enum RoundOutcome
{
    Draw,
    Win,
    Lose
}

public class GameRules
{
    public RoundOutcome GetOutcome(int playerIndex, int computerIndex, int moveCount)
    {
        if (playerIndex == computerIndex)
        {
            return RoundOutcome.Draw;
        }

        int distance = (playerIndex - computerIndex + moveCount) % moveCount;
        if (distance <= HalfOf(moveCount))
        {
            return RoundOutcome.Win;
        }
        return RoundOutcome.Lose;
    }

    public List<int> GetBeatenMoves(int index, int moveCount)
    {
        List<int> result = new List<int>();
        for (int step = 1; step <= HalfOf(moveCount); step++)
        {
            result.Add((index - step + moveCount) % moveCount);
        }
        return result;
    }

    public List<int> GetMovesBeating(int index, int moveCount)
    {
        List<int> result = new List<int>();
        for (int step = 1; step <= HalfOf(moveCount); step++)
        {
            result.Add((index + step) % moveCount);
        }
        return result;
    }

    public int HalfOf(int moveCount)
    {
        return (moveCount - 1) / 2;
    }
}
