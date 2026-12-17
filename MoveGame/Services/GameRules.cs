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

        int half = (moveCount - 1) / 2;
        int distance = (playerIndex - computerIndex + moveCount) % moveCount;

        if (distance >= 1 && distance <= half)
        {
            return RoundOutcome.Win;
        }
        return RoundOutcome.Lose;
    }

    public List<int> GetBeatenMoves(int index, int moveCount)
    {
        List<int> result = new List<int>();
        int half = (moveCount - 1) / 2;
        for (int step = 1; step <= half; step++)
        {
            result.Add((index - step + moveCount) % moveCount);
        }
        return result;
    }

    public List<int> GetMovesBeating(int index, int moveCount)
    {
        List<int> result = new List<int>();
        int half = (moveCount - 1) / 2;
        for (int step = 1; step <= half; step++)
        {
            result.Add((index + step) % moveCount);
        }
        return result;
    }

    public int IndexOfMove(List<string> moves, string name)
    {
        for (int i = 0; i < moves.Count; i++)
        {
            if (moves[i] == name)
            {
                return i;
            }
        }
        return -1;
    }
}
