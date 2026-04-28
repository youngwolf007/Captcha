using CaptchaApi.Data;
using CaptchaApi.Models;
using DNTCaptcha.Core;

namespace CaptchaApi.Services;

public class CaptchaValidationService(
    IDNTCaptchaValidatorService captchaValidator,
    CaptchaBindingStore bindingStore,
    IHttpContextAccessor httpContextAccessor)
{
    public const string InputKey = nameof(CaptchaInput);

    public bool Validate()
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext is null) return false;
        if (httpContext.Items[InputKey] is not CaptchaInput input) return false;

        if (!captchaValidator.HasRequestValidCaptchaEntry()) return false;

        return bindingStore.ConsumeAndValidate(input.DNTCaptchaToken, input.BuildContext());
    }
}
