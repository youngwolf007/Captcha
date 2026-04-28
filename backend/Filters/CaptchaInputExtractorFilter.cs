using CaptchaApi.Models;
using CaptchaApi.Services;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CaptchaApi.Filters;

public class CaptchaInputExtractorFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var input = context.ActionArguments.Values.OfType<CaptchaInput>().FirstOrDefault();
        if (input is not null)
            context.HttpContext.Items[CaptchaValidationService.InputKey] = input;

        await next();
    }
}
