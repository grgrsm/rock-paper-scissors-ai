using Microsoft.AspNetCore.Mvc;
using MoveGame.Models;

namespace MoveGame.Controllers;

public abstract class ApiController : Controller
{
    protected IActionResult Fail(int statusCode, string message)
    {
        return StatusCode(statusCode, new ErrorResponse { Error = message });
    }

    protected IActionResult ToActionResult<T>(Result<T> result)
    {
        if (result.Error != "")
        {
            return Fail(400, result.Error);
        }
        return Ok(result.Value);
    }
}
