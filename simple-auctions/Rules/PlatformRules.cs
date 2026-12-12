namespace SimpleAuctions.Rules;

public static class PlatformRules
{
    public static bool Validate(int platformId)
    {
        return platformId > 0;
    }
}