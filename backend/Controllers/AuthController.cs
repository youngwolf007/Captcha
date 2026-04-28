using CaptchaApi.Data;
using CaptchaApi.Models;
using CaptchaApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CaptchaApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(UserStore userStore, CaptchaValidationService captchaValidation) : ControllerBase
{
    [HttpPost("reset-password")]
    [EnableRateLimiting("reset-password")]
    public IActionResult ResetPassword([FromForm] ResetPasswordRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { success = false, message = "Invalid request." });

        if (!captchaValidation.Validate())
            return BadRequest(new { success = false, message = "Invalid or expired captcha. Please refresh and try again." });

        if (request.NewPassword != request.ConfirmPassword)
            return BadRequest(new { success = false, message = "Passwords do not match." });

        if (!userStore.UserExists(request.Email))
            return NotFound(new { success = false, message = "No account found with that email." });

        userStore.UpdatePassword(request.Email, request.NewPassword);
        return Ok(new { success = true, message = "Password reset successfully!" });
    }
}
