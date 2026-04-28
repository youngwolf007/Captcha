using CaptchaApi.Data;
using CaptchaApi.Models;
using DNTCaptcha.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CaptchaApi.Filters;

public class ValidateCaptchaFilter(
    IDNTCaptchaValidatorService captchaValidator,
    CaptchaBindingStore bindingStore) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var input = context.ActionArguments.Values.OfType<CaptchaInput>().FirstOrDefault();

        if (input is null
            || !captchaValidator.HasRequestValidCaptchaEntry()
            || !bindingStore.ConsumeAndValidate(input.DNTCaptchaToken, input.BuildContext()))
        {
            context.Result = new BadRequestObjectResult(new
            {
                success = false,
                message = "Invalid or expired captcha. Please refresh and try again."
            });
            return;
        }

        await next();
    }
}

public class ValidateCaptchaAttribute() : TypeFilterAttribute(typeof(ValidateCaptchaFilter));
