using Microsoft.AspNetCore.Mvc;
using MoveGame.Models;
using MoveGame.Services;

namespace MoveGame.Controllers;

public class GameController : Controller
{
    private readonly GameRules _rules;
    private readonly MoveSetValidator _validator;
    private readonly MoveNameGenerator _nameGenerator;
    private readonly HmacService _hmacService;

    public GameController(
        GameRules rules,
        MoveSetValidator validator,
        MoveNameGenerator nameGenerator,
        HmacService hmacService)
    {
        _rules = rules;
        _validator = validator;
        _nameGenerator = nameGenerator;
        _hmacService = hmacService;
    }

    [HttpPost]
    public IActionResult Start([FromBody] StartRequest request)
    {
        string error = _validator.Validate(request.Moves);
        if (error != "")
        {
            return BadRequest(CreateError(error));
        }

        StartResponse response = _hmacService.StartRound(request.Moves);
        return Ok(response);
    }

    [HttpPost]
    public IActionResult Play([FromBody] PlayRequest request)
    {
        string error = _validator.Validate(request.Moves);
        if (error != "")
        {
            return BadRequest(CreateError(error));
        }

        RoundSecret secret = _hmacService.OpenToken(request.Token);
        if (secret == null)
        {
            return BadRequest(CreateError("This round has expired. A new round has been started."));
        }

        int computerIndex = _rules.IndexOfMove(request.Moves, secret.ComputerMove);
        if (computerIndex < 0)
        {
            return BadRequest(CreateError("The moves changed after the round started. A new round has been started."));
        }

        int playerIndex = _rules.IndexOfMove(request.Moves, request.PlayerMove);
        if (playerIndex < 0)
        {
            return BadRequest(CreateError("Unknown move."));
        }

        RoundOutcome outcome = _rules.GetOutcome(playerIndex, computerIndex, request.Moves.Count);

        PlayResponse response = new PlayResponse();
        response.PlayerMove = request.PlayerMove;
        response.ComputerMove = secret.ComputerMove;
        response.Outcome = outcome.ToString();
        response.Key = secret.KeyHex;
        response.Message = secret.ComputerMove;
        response.Hmac = _hmacService.ComputeHmac(secret.KeyHex, secret.ComputerMove);
        return Ok(response);
    }

    [HttpPost]
    public async Task<IActionResult> NewMoveName([FromBody] NameRequest request)
    {
        if (request.ExistingNames == null)
        {
            request.ExistingNames = new List<string>();
        }
        if (request.ExistingNames.Count >= MoveSetValidator.MaxMoves)
        {
            return BadRequest(CreateError("No more than " + MoveSetValidator.MaxMoves + " moves are allowed."));
        }

        string name = await _nameGenerator.CreateNameAsync(request.ExistingNames);
        if (name == "")
        {
            return StatusCode(503, CreateError("Could not get a new name right now. Please try again."));
        }

        NameResponse response = new NameResponse();
        response.Name = name;
        return Ok(response);
    }

    private ErrorResponse CreateError(string message)
    {
        ErrorResponse error = new ErrorResponse();
        error.Error = message;
        return error;
    }
}
