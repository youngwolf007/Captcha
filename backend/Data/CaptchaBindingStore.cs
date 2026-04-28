using Microsoft.Extensions.Caching.Memory;

namespace CaptchaApi.Data;

// Binds a captcha token to an arbitrary context string supplied by the caller.
// Prevents replaying a captcha solved in one form/context against a different one.
public class CaptchaBindingStore
{
    private readonly IMemoryCache _cache;
    private const string Prefix = "captcha_bind_";

    public CaptchaBindingStore(IMemoryCache cache) => _cache = cache;

    public void Bind(string captchaToken, string context) =>
        _cache.Set(Prefix + captchaToken, context, TimeSpan.FromMinutes(7));

    // Returns true only if the token exists AND was bound to this exact context.
    // Removes the binding on first call (one-time use).
    public bool ConsumeAndValidate(string captchaToken, string context)
    {
        var key = Prefix + captchaToken;
        if (!_cache.TryGetValue<string>(key, out var boundContext))
            return false;

        _cache.Remove(key);
        return string.Equals(boundContext, context, StringComparison.Ordinal);
    }
}
