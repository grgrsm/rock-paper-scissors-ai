using Microsoft.AspNetCore.Mvc;
using MoveGame.Models;
using MoveGame.Services;

namespace MoveGame.Controllers;

public class HelpController : ApiController
{
    private readonly MoveSetValidator _validator;
    private readonly HelpBotService _helpBot;
    private readonly AppSettings _settings;
    private readonly ILogger<HelpController> _logger;

    public HelpController(
        MoveSetValidator validator,
        HelpBotService helpBot,
        AppSettings settings,
        ILogger<HelpController> logger)
    {
        _validator = validator;
        _helpBot = helpBot;
        _settings = settings;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Ask([FromBody] AskRequest request)
    {
        string error = ValidateRequest(request);
        if (error != "")
        {
            return Fail(StatusCodes.Status400BadRequest, error);
        }
        if (!_helpBot.IsConfigured())
        {
            return Fail(StatusCodes.Status503ServiceUnavailable, HelpErrors.NotConfigured);
        }

        try
        {
            string answer = await _helpBot.AskAsync(request.Question.Trim(), request.Moves);
            return Ok(new AskResponse { Answer = answer });
        }
        catch (GeminiException ex)
        {
            _logger.LogWarning(ex, "The model API returned status {Status} ({Code}).", ex.StatusCode, ex.Code);
            return Fail(StatusCodes.Status502BadGateway, ex.Code);
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "The model API did not answer in time.");
            return Fail(StatusCodes.Status502BadGateway, HelpErrors.Timeout);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "The model API could not be reached.");
            return Fail(StatusCodes.Status502BadGateway, HelpErrors.Unreachable);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "The model API answer could not be read.");
            return Fail(StatusCodes.Status502BadGateway, HelpErrors.BadResponse);
        }
    }

    private string ValidateRequest(AskRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
        {
            return HelpErrors.QuestionEmpty;
        }
        if (request.Question.Length > _settings.MaxQuestionLength)
        {
            return HelpErrors.QuestionTooLong;
        }
        return _validator.Validate(request.Moves);
    }
}
