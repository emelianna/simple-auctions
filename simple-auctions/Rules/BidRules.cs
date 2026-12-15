namespace SimpleAuctions.Rules;

public static class BidRules
{
    public static string? Validate(decimal amount, decimal? highestBid = null, bool isBuyNow = false)
    {
        if (amount <= 0)
            return "Amount must be greater than zero.";

        if (decimal.Round(amount, 2) != amount)
            return "Amount must have at most two decimal places.";
        
        if (!isBuyNow && highestBid.HasValue && amount < highestBid.Value * 1.05m)
            return "Bid must be at least 5% higher than the highest bid.";
        return null;
    }

    public static string? ValidateNotEnded(DateTimeOffset endTime, DateTimeOffset now)
    {
        if (now >= endTime) return "Auction has ended.";
        return null;
    }

    public static string? ValidateFirstBid(decimal amount, decimal? highestBid, decimal startAmount)
    {
        if (!highestBid.HasValue && amount < startAmount)
            return "Bid must be at least the start amount.";
        return null;
    }

    public static bool IsBuyNow(decimal amount, decimal? buyNow = null)
    {
        if (buyNow.HasValue && amount >= buyNow.Value) return true;
        else return false; 
    }

    public static string? ValidateNotSeller(int sellerId, int buyerId)
    {
        if (sellerId == buyerId)
            return "Sellers cannot bid on their own auction.";
        return null;
    }

    public static string? ValidateAuctionStatus(string auctionStatus)
    {
        if ( auctionStatus == "Ongoing") return null;
        return "Auction is not ongoing.";
    }
}
