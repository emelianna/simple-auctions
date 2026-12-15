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

    public static string? ValidateBuyNowAmount(decimal? buyNowAmount, decimal startAmount)
    {
        if (buyNowAmount is null)
            return null;

        decimal amount = buyNowAmount.Value;
        if (decimal.Round(amount, 2) != amount)
            return "Buy now amount must have at most two decimal places.";

        if (amount < startAmount)
            return "Buy now amount must be at least the start amount.";

        if (amount > 9999999999.99m)
            return "Buy now amount must be at most 9999999999.99.";

        return null;
    }
}
