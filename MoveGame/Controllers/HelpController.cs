using Microsoft.AspNetCore.Mvc;
using MoveGame.Models;
using MoveGame.Services;

namespace MoveGame.Controllers;

public class HelpController : Controller
{
    private readonly MoveSetValidator _validator;
    private readonly HelpBotService _helpBot;

    public HelpController(MoveSetValidator validator, HelpBotService helpBot)
    {
        _validator = validator;
        _helpBot = helpBot;
    }

    [HttpPost]
    public async Task<IActionResult> Ask([FromBody] AskRequest request)
    {
        string error = _validator.Validate(request.Moves);
        if (error != "")
        {
            return BadRequest(CreateError(error));
        }
        if (string.IsNullOrWhiteSpace(request.Question))
        {
            return BadRequest(CreateError("Please type a question."));
        }
        if (request.Question.Length > 300)
        {
            return BadRequest(CreateError("Please keep the question under 300 characters."));
        }

        AskResponse response = await _helpBot.AskAsync(request.Question.Trim(), request.Moves);
        return Ok(response);
    }

    private ErrorResponse CreateError(string message)
    {
        ErrorResponse error = new ErrorResponse();
        error.Error = message;
        return error;
    }
}
