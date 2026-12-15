namespace SimpleAuctions.Rules;

public static class AuctionRules
{
    public static string? ValidateStartAmount(decimal startAmount)
    {
        if (startAmount < 1)
            return "Start amount must be at least 1.";

        if (decimal.Round(startAmount, 2) != startAmount)
            return "Start amount must have at most two decimal places.";
            
        if (startAmount > 9999999999.99m)
            return "Start amount must be at most 9999999999.99.";  

        return null;
    }
}