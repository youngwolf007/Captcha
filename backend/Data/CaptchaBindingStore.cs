using Microsoft.Extensions.Caching.Memory;

namespace CaptchaApi.Data;

// Binds a captcha token to the email it was generated for.
// Prevents using a captcha solved for site A on email B (relay attack).
public class CaptchaBindingStore
{
    private readonly IMemoryCache _cache;
    private const string Prefix = "captcha_bind_";

    public CaptchaBindingStore(IMemoryCache cache) => _cache = cache;

    public void Bind(string captchaToken, string email) =>
        _cache.Set(Prefix + captchaToken, email.ToLowerInvariant(), TimeSpan.FromMinutes(7));

    // Returns true only if token exists AND was bound to this exact email.
    // Removes the binding on first call (one-time use, mirrors DNTCaptcha's own behaviour).
    public bool ConsumeAndValidate(string captchaToken, string email)
    {
        var key = Prefix + captchaToken;
        if (!_cache.TryGetValue<string>(key, out var boundEmail))
            return false;

        _cache.Remove(key);
        return string.Equals(boundEmail, email.ToLowerInvariant(), StringComparison.Ordinal);
    }
}
