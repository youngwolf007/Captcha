using CaptchaApi.Data;
using DNTCaptcha.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CaptchaApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CaptchaController(IDNTCaptchaApiProvider captchaApiProvider, CaptchaBindingStore bindingStore)
    : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting("get-captcha")]
    public IActionResult Generate([FromBody] CaptchaRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Context))
            return BadRequest(new { message = "A context value is required to generate a captcha." });

        var result = captchaApiProvider.CreateDNTCaptcha(new DNTCaptchaTagHelperHtmlAttributes
        {
            DisplayMode = DisplayMode.SumOfTwoNumbers,
            Language = Language.English,
            Max = 200,
            Min = 1
        });

        bindingStore.Bind(result.DntCaptchaTokenValue, request.Context);

        return Ok(result);
    }
}

public record CaptchaRequest(string Context);
