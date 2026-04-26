using CaptchaApi.Data;
using DNTCaptcha.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CaptchaApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CaptchaController : ControllerBase
{
    private readonly IDNTCaptchaApiProvider _captchaApiProvider;
    private readonly CaptchaBindingStore _bindingStore;

    public CaptchaController(IDNTCaptchaApiProvider captchaApiProvider, CaptchaBindingStore bindingStore)
    {
        _captchaApiProvider = captchaApiProvider;
        _bindingStore = bindingStore;
    }

    // email is required so the captcha is bound to the requesting email at generation time.
    // A token generated for alice@example.com cannot be used for bob@example.com.
    [HttpGet]
    [EnableRateLimiting("get-captcha")]
    public IActionResult Get([FromQuery] string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return BadRequest(new { message = "Email is required to generate a captcha." });

        var result = _captchaApiProvider.CreateDNTCaptcha(new DNTCaptchaTagHelperHtmlAttributes
        {
            DisplayMode = DisplayMode.SumOfTwoNumbers,
            Language = Language.English,
            Max = 200,
            Min = 1
        });

        _bindingStore.Bind(result.DntCaptchaTokenValue, email);

        return Ok(result);
    }
}
