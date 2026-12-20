using MoveGame.Models;

namespace MoveGame.Services;

public class GameService
{
    private readonly GameRules _rules;
    private readonly MoveSetValidator _validator;
    private readonly HmacService _hmacService;

    public GameService(GameRules rules, MoveSetValidator validator, HmacService hmacService)
    {
        _rules = rules;
        _validator = validator;
        _hmacService = hmacService;
    }

    // Starts a round: the computer commits to a move and only the HMAC is returned.
    public Result<StartResponse> Start(List<string> moves)
    {
        string error = _validator.Validate(moves);
        if (error != "")
        {
            return Result<StartResponse>.Fail(error);
        }
        return Result<StartResponse>.Success(_hmacService.StartRound(moves));
    }

    // Finishes a round: decides the outcome and reveals the computer's move and the key.
    public Result<PlayResponse> Play(PlayRequest request)
    {
        string error = _validator.Validate(request.Moves);
        if (error != "")
        {
            return Result<PlayResponse>.Fail(error);
        }

        RoundSecret secret = _hmacService.OpenToken(request.Token);
        if (secret == null)
        {
            return Result<PlayResponse>.Fail("This round has expired. A new round has been started.");
        }

        int computerIndex = request.Moves.IndexOf(secret.ComputerMove);
        if (computerIndex < 0)
        {
            return Result<PlayResponse>.Fail("The moves changed after the round started. A new round has been started.");
        }

        int playerIndex = request.Moves.IndexOf(request.PlayerMove);
        if (playerIndex < 0)
        {
            return Result<PlayResponse>.Fail("Unknown move.");
        }

        RoundOutcome outcome = _rules.GetOutcome(playerIndex, computerIndex, request.Moves.Count);
        return Result<PlayResponse>.Success(BuildResponse(request.PlayerMove, secret, outcome));
    }

    private PlayResponse BuildResponse(string playerMove, RoundSecret secret, RoundOutcome outcome)
    {
        PlayResponse response = new PlayResponse();
        response.PlayerMove = playerMove;
        response.ComputerMove = secret.ComputerMove;
        response.Outcome = outcome.ToString();
        response.Key = secret.KeyHex;
        return response;
    }
}
