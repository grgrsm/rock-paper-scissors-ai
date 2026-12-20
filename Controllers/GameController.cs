using Microsoft.AspNetCore.Mvc;
using MoveGame.Models;
using MoveGame.Services;

namespace MoveGame.Controllers;

public class GameController : ApiController
{
    private readonly GameService _game;
    private readonly MoveNameGenerator _nameGenerator;
    private readonly AppSettings _settings;

    public GameController(GameService game, MoveNameGenerator nameGenerator, AppSettings settings)
    {
        _game = game;
        _nameGenerator = nameGenerator;
        _settings = settings;
    }

    [HttpPost]
    public IActionResult Start([FromBody] StartRequest request)
    {
        return ToActionResult(_game.Start(request.Moves));
    }

    [HttpPost]
    public IActionResult Play([FromBody] PlayRequest request)
    {
        return ToActionResult(_game.Play(request));
    }

    [HttpPost]
    public async Task<IActionResult> NewMoveName([FromBody] NameRequest request)
    {
        List<string> existing = request.ExistingNames ?? new List<string>();
        if (existing.Count >= _settings.MaxMoves)
        {
            return Fail(400, "No more than " + _settings.MaxMoves + " moves are allowed.");
        }

        string name = await _nameGenerator.CreateNameAsync(existing);
        if (name == "")
        {
            return Fail(503, "Could not get a new name right now. Please try again.");
        }
        return Ok(new NameResponse { Name = name });
    }
}
