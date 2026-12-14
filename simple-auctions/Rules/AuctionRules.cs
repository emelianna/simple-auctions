namespace SimpleAuctions.Rules;

public static class AuctionRules
{
    public static string? ValidateStartAmount(decimal startAmount)
    {
        if (startAmount < 1)
            return "Start amount must be at least 1.";

        return null;
    }
}