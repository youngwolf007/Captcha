using CaptchaApi.Data;
using CaptchaApi.Models;
using DNTCaptcha.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CaptchaApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserStore _userStore;
    private readonly IDNTCaptchaValidatorService _captchaValidator;
    private readonly CaptchaBindingStore _bindingStore;

    public AuthController(
        UserStore userStore,
        IDNTCaptchaValidatorService captchaValidator,
        CaptchaBindingStore bindingStore)
    {
        _userStore = userStore;
        _captchaValidator = captchaValidator;
        _bindingStore = bindingStore;
    }

    // Captcha values sent as query params — DNTCaptchaValidatorService reads from query when form is absent:
    // ?DNTCaptchaInputName=DNTCaptchaText&DNTCaptchaText={userInput}&DNTCaptchaToken={token}
    [HttpPost("reset-password")]
    [EnableRateLimiting("reset-password")]
    public IActionResult ResetPassword([FromBody] ResetPasswordRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { success = false, message = "Invalid request." });

        // 1. Validate the captcha answer (DNTCaptcha removes the token from cache here)
        if (!_captchaValidator.HasRequestValidCaptchaEntry())
            return BadRequest(new { success = false, message = "Invalid captcha. Please try again." });

        // 2. Validate email binding — ensures the captcha was generated specifically for this email,
        //    not relayed from a captcha generated for a different target.
        var captchaToken = HttpContext.Request.Query["DNTCaptchaToken"].ToString();
        if (!_bindingStore.ConsumeAndValidate(captchaToken, request.Email))
            return BadRequest(new { success = false, message = "Captcha was not issued for this email. Please refresh and try again." });

        if (request.NewPassword != request.ConfirmPassword)
            return BadRequest(new { success = false, message = "Passwords do not match." });

        if (!_userStore.UserExists(request.Email))
            return NotFound(new { success = false, message = "No account found with that email." });

        _userStore.UpdatePassword(request.Email, request.NewPassword);
        return Ok(new { success = true, message = "Password reset successfully!" });
    }
}
