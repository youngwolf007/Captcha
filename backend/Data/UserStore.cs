namespace CaptchaApi.Data;

public class UserStore
{
    private readonly Dictionary<string, string> _users = new(StringComparer.OrdinalIgnoreCase)
    {
        ["alice@example.com"] = "Password123!",
        ["bob@example.com"] = "Secret456!",
        ["demo@example.com"] = "Demo@2024"
    };

    public bool UserExists(string email) => _users.ContainsKey(email);

    public bool UpdatePassword(string email, string newPassword)
    {
        if (!_users.ContainsKey(email)) return false;
        _users[email] = newPassword;
        return true;
    }
}
