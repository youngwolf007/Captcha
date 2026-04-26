using System.Threading.RateLimiting;
using CaptchaApi.Data;
using CaptchaApi.Services;
using DNTCaptcha.Core;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();

builder.Services.AddDNTCaptcha(options =>
    options.UseMemoryCacheStorageProvider()
           .ShowThousandsSeparators(false)
           .WithNoise(baseFrequencyX: 0.015f, baseFrequencyY: 0.015f, numOctaves: 1, seed: 0)
           .WithEncryptionKey("D$3kP@9mXq!2nBv#7rLtYu8wZa5cFj6")
           .AbsoluteExpiration(minutes: 7)
           .InputNames(new DNTCaptchaComponent
           {
               CaptchaHiddenInputName = "DNTCaptchaText",
               CaptchaHiddenTokenName = "DNTCaptchaToken",
               CaptchaInputName = "DNTCaptchaText"
           })
           .Identifier("dntCaptcha"));

builder.Services.AddSingleton<ICaptchaImageProvider, NoisyCaptchaImageProvider>();

builder.Services.AddRateLimiter(options =>
{
    // Lenient: allows a user to load/refresh the captcha image up to 20 times per 15 min.
    // Still prevents bulk captcha generation for relay farms and memory-cache flooding.
    options.AddFixedWindowLimiter("get-captcha", opt =>
    {
        opt.Window = TimeSpan.FromMinutes(15);
        opt.PermitLimit = 20;
        opt.QueueLimit = 0;
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });

    // Tight: 5 reset attempts per IP per 15-minute window.
    options.AddFixedWindowLimiter("reset-password", opt =>
    {
        opt.Window = TimeSpan.FromMinutes(15);
        opt.PermitLimit = 5;
        opt.QueueLimit = 0;
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });

    options.RejectionStatusCode = 429;
    options.OnRejected = async (ctx, _) =>
    {
        ctx.HttpContext.Response.ContentType = "application/json";
        await ctx.HttpContext.Response.WriteAsync(
            "{\"success\":false,\"message\":\"Too many attempts. Please wait 15 minutes.\"}");
    };
});

builder.Services.AddCors(opt =>
    opt.AddDefaultPolicy(p =>
        p.WithOrigins("http://localhost:5173")
         .AllowAnyHeader()
         .AllowAnyMethod()));

builder.Services.AddSingleton<UserStore>();
builder.Services.AddSingleton<CaptchaBindingStore>();

var app = builder.Build();

app.UseCors();
app.UseRateLimiter();
app.UseRouting();
app.MapControllers();

app.Run();
