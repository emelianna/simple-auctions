namespace SimpleAuctions.Rules;

public static class LoginRules
{
    public static string? Validate(string? email, string? password)
    {
        if (string.IsNullOrWhiteSpace(email)
            || string.IsNullOrWhiteSpace(password)
            || email.Length > 254
            || password.Length > 128)
            return "A valid email and password are required.";
        return null;
    }
}