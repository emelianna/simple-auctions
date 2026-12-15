using SimpleAuctions.Rules;
namespace SimpleAuctions.Tests.Rules;
public class BidRulesTests
{
    [Fact]
    public void Validate_SmallestValidAmount_ReturnsNull()
    {
        // Setup
        decimal amount = 0.01m;
        // When
        var result = BidRules.Validate(amount);
        // Then
        Assert.Null(result);
    }
    [Fact]
    public void TM_BID_05_Validate_BelowFivePercentOverHighest_ReturnsError()
    {
        // Setup
        decimal highestBid = 100m;
        decimal amount = 104.99m;
        // when 
        var result = BidRules.Validate(amount, highestBid);
        // Then
        Assert.Equal("Bid must be at least 5% higher than the highest bid.", result);
    }
    [Fact]
    public void Validate_ExactlyFivePrecentOverHighest_ReturnsNull()
    {
        // Setup
        decimal highestBid = 100m;
        decimal amount = 105;
        // When
        var result = BidRules.Validate(amount, highestBid);
        // Then
        Assert.Null(result);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-10)]
    public void TM_BID_07_08_Validate_ZeroOrNegativeAmount_ReturnsError(int amount)
    {
        // When
        var result = BidRules.Validate(amount);

        // Then
        Assert.Equal("Amount must be greater than zero.", result);
    }
    
    [Fact]
    public void TM_BID_14_ValidateNotEnded_AfterEndTime_ReturnsError()
    {
        // Setup
        var now = new DateTimeOffset(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var endTime = now.AddSeconds(-1);
        // When
        var result = BidRules.ValidateNotEnded(endTime, now);
        // Then
        Assert.Equal("Auction has ended.", result);
    }

    [Fact]
    public void TM_BID_14_ValidateNotEnded_ExactlyAtEndTime_ReturnsError()
    {
        // Setup
        var now = new DateTimeOffset(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var endTime = now;
        // When
        var result = BidRules.ValidateNotEnded(endTime, now);
        // Then
        Assert.Equal("Auction has ended.", result);
    }

    [Fact]
    public void TM_BID_14_ValidateNotEnded_OneSecondBeforeEndTime_ReturnsNull()
    {
        // Setup
        var now = new DateTimeOffset(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var endTime = now.AddSeconds(1);
        // When
        var result = BidRules.ValidateNotEnded(endTime, now);
        // Then
        Assert.Null(result);
    }

    [Theory]
    [InlineData(210.00, 200.00)]
    [InlineData(200.00, 200.00)]
    public void IsBuyNow_AmountEqualOrAboveBuyNow_ReturnsTrue(decimal buyerAmount, decimal buyNowPrice)
    {
        // Setup
        var amount = buyerAmount;
        var buyNow = buyNowPrice;
        // When 
        var result = BidRules.IsBuyNow(amount, buyNow);
        // Then
        Assert.True(result);
    }
    [Fact]  
    public void IsBuyNow_NoBuyNowPrice_ReturnsFalse()
    {
        // Setup
        decimal amount = 210.00m;
        decimal? buyNow = null;
        // When 
        var result = BidRules.IsBuyNow(amount, buyNow);
        // Then
        Assert.False(result);
    }
    
    [Theory]
    [InlineData(100.00, 200.00)]
    [InlineData(199.99, 200.00)]
    [InlineData(199.50, 200.00)]
    public void IsBuyNow_AmountBelowBuyNow_ReturnsFalse(decimal buyerAmount, decimal buyNowPrice)
    {
        // Setup
        var amount = buyerAmount;
        var buyNow = buyNowPrice;
        // When 
        var result = BidRules.IsBuyNow(amount, buyNow);
        // Then
        Assert.False(result);
    }

    [Fact]
    public void TM_BID_21_ValidateNotSeller_BuyerIsSeller_ReturnsError()
    {
        // Setup
        var sellerId = 1;
        var buyerId = 1;
        // When
        var result = BidRules.ValidateNotSeller(sellerId, buyerId);
        // Then
        Assert.Equal("Sellers cannot bid on their own auction.", result);
    }

    [Fact]
    public void ValidateNotSeller_BuyerIsNotSeller_ReturnsNull()
    {
        // Setup
        var sellerId = 1;
        var buyerId = 4;
        // When
        var result = BidRules.ValidateNotSeller(sellerId, buyerId);
        // Then
        Assert.Null(result);
    }

    [Fact]
    public void ValidateAuctionStatus_StatusIsOngoing_ReturnsNull()
    {
        // Setup
        var status = "Ongoing";
        // When
        var result = BidRules.ValidateAuctionStatus(status);
        // Then
        Assert.Null(result);
    }

    [Theory]
    [InlineData("Ended")]
    [InlineData("Cancelled")]
    [InlineData("Sold")]
    public void TM_BID_20_ValidateAuctionStatus_StatusNotOngoing_ReturnsError(string status)
    {
        // When
        var result = BidRules.ValidateAuctionStatus(status);
        // Then
        Assert.Equal("Auction is not ongoing.", result);
    }

    [Fact]
    public void TM_BID_22_Validate_BuyNowBelowFivePercent_ReturnsNull()
    {
        // Setup
        decimal highestBid = 190.00m;
        decimal amount = 195.00m;
        // When
        var result = BidRules.Validate(amount, highestBid, isBuyNow: true);
        // Then
        Assert.Null(result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void TM_BID_22_Validate_BuyNowZeroOrNegative_ReturnsError(int amount)
    {
        // Setup
        decimal highestBid = 190.00m;
        // When
        var result = BidRules.Validate(amount, highestBid, isBuyNow: true);
        // Then
        Assert.Equal("Amount must be greater than zero.", result);
    }

    [Theory]
    [InlineData(50.0)]
    [InlineData(99.99)]
    public void TM_BID_23_ValidateFirstBid_BelowStartAmount_ReturnsError(double amount)
    {
        // Setup
        decimal startAmount = 100m;

        // When
        var result = BidRules.ValidateFirstBid((decimal)amount, null, startAmount);

        // Then
        Assert.Equal("Bid must be at least the start amount.", result);
    }

    [Theory]
    [InlineData(100.0)]
    [InlineData(150.0)]
    public void TM_BID_23_ValidateFirstBid_AtOrAboveStartAmount_ReturnsNull(double amount)
    {
        // Setup
        decimal startAmount = 100m;

        // When
        var result = BidRules.ValidateFirstBid((decimal)amount, null, startAmount);

        // Then
        Assert.Null(result);
    }

    [Fact]
    public void TM_BID_23_ValidateFirstBid_WhenBidsExist_ReturnsNull()
    {
        // Setup
        decimal startAmount = 100m;
        decimal highestBid = 40m;

        // When
        var result = BidRules.ValidateFirstBid(50m, highestBid, startAmount);

        // Then
        Assert.Null(result);
    }
}
