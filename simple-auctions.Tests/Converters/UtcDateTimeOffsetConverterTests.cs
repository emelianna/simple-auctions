using System.Text.Json;
using SimpleAuctions.Converters;

namespace SimpleAuctions.Tests;

public class UtcDateTimeOffsetConverterTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new UtcDateTimeOffsetConverter() }
    };

    [Fact]
    public void TM_AUC_19_Read_TimeWithoutTimezone_IsTreatedAsUtc()
    {
        // Given
        string json = "\"2030-01-01T12:00:00\"";
        // When
        DateTimeOffset result = JsonSerializer.Deserialize<DateTimeOffset>(json, Options);
        // Then
        Assert.Equal(new DateTimeOffset(2030, 1, 1, 12, 0, 0, TimeSpan.Zero), result);
        Assert.Equal(TimeSpan.Zero, result.Offset);
    }

    [Theory]
    [InlineData("2030-01-01T12:00:00Z", 12)]
    [InlineData("2030-01-01T12:00:00+01:00", 11)]
    [InlineData("2030-01-01T12:00:00.000Z", 12)]
    public void Read_IsoFormatWithTimezone_ReturnsCorrectUtcTime(string endTime, int expectedUtcHour)
    {
        // Given
        string json = $"\"{endTime}\"";
        // When
        DateTimeOffset result = JsonSerializer.Deserialize<DateTimeOffset>(json, Options);
        // Then
        Assert.Equal(new DateTimeOffset(2030, 1, 1, expectedUtcHour, 0, 0, TimeSpan.Zero), result);
    }

    [Theory]
    [InlineData("01/02/2030")]
    [InlineData("2030-01-01 12:00")]
    [InlineData("12:00")]
    [InlineData("Jan 1 2030")]
    [InlineData("")]
    public void Read_NonIsoFormat_ThrowsJsonException(string endTime)
    {
        // Given
        string json = $"\"{endTime}\"";
        // When
        var exception = Record.Exception(() => JsonSerializer.Deserialize<DateTimeOffset>(json, Options));
        // Then
        Assert.IsType<JsonException>(exception);
    }

    [Fact]
    public void TM_AUC_20_Read_TextInsteadOfDate_ThrowsJsonException()
    {
        // Given
        string json = "\"tomorrow\"";
        // When
        var exception = Record.Exception(() => JsonSerializer.Deserialize<DateTimeOffset>(json, Options));
        // Then
        Assert.IsType<JsonException>(exception);
    }
}