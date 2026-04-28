using CaptchaApi.Data;
using CaptchaApi.Filters;
using CaptchaApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CaptchaApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(UserStore userStore) : ControllerBase
{
    [HttpPost("reset-password")]
    [EnableRateLimiting("reset-password")]
    [ValidateCaptcha]
    public IActionResult ResetPassword([FromForm] ResetPasswordRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { success = false, message = "Invalid request." });

        if (request.NewPassword != request.ConfirmPassword)
            return BadRequest(new { success = false, message = "Passwords do not match." });

        if (!userStore.UserExists(request.Email))
            return NotFound(new { success = false, message = "No account found with that email." });

        userStore.UpdatePassword(request.Email, request.NewPassword);
        return Ok(new { success = true, message = "Password reset successfully!" });
    }
}
