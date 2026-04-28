namespace CaptchaApi.Models;

public abstract class CaptchaInput
{
    public string DNTCaptchaToken { get; set; } = string.Empty;
    public string DNTCaptchaText { get; set; } = string.Empty;
    public string DNTCaptchaInputText { get; set; } = string.Empty;

    // Builds context from all properties of the concrete type that are not
    // part of CaptchaInput itself, sorted alphabetically for determinism.
    // Format: {typename}:{prop}={value}:...
    // Override only if custom context logic is needed.
    public virtual string BuildContext()
    {
        var baseProps = typeof(CaptchaInput)
            .GetProperties()
            .Select(p => p.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var parts = GetType()
            .GetProperties()
            .Where(p => !baseProps.Contains(p.Name))
            .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .Select(p => $"{p.Name.ToLowerInvariant()}={p.GetValue(this)?.ToString()?.ToLowerInvariant() ?? string.Empty}");

        return string.Join(":", parts);
    }
}
