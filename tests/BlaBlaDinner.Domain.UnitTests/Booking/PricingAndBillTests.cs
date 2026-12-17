using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Services;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Booking;

public class PricingAndBillTests
{
    private static readonly DateTime Now = BookingTestData.Now;

    [Fact]
    public void Quote_ReturnsDeterministicBreakdownAndValidityWindow()
    {
        var offer = BookingTestData.CreateOffer(priceAmount: 1500, availableSlots: 5);

        var quote = PricingService.Quote(offer, slots: 2, BookingTestData.Config, Now);

        Assert.False(quote.IsError);
        Assert.Equal(3000, quote.Value.Breakdown.Subtotal.Amount);
        Assert.Equal(150, quote.Value.Breakdown.PlatformFee.Amount);
        Assert.Equal(540, quote.Value.Breakdown.Tax.Amount);
        Assert.Equal(3690, quote.Value.Breakdown.Total.Amount);
        Assert.Equal("INR", quote.Value.Breakdown.Total.Currency);
        Assert.Equal(3, quote.Value.Breakdown.Lines.Count);
        Assert.Equal(5, quote.Value.AvailableSlots);
        Assert.Equal(Now.AddMinutes(PricingService.DefaultQuoteValidityMinutes), quote.Value.ValidUntilUtc);
    }

    [Fact]
    public void Quote_WithSlotsOutsideOffer_ReturnsSlotOutOfRange()
    {
        var offer = BookingTestData.CreateOffer(minSlots: 2, maxSlots: 4, availableSlots: 2);

        var belowMin = PricingService.Quote(offer, 1, BookingTestData.Config, Now);
        var aboveMax = PricingService.Quote(offer, 5, BookingTestData.Config, Now);
        var aboveAvailable = PricingService.Quote(
            BookingTestData.CreateOffer(minSlots: 1, maxSlots: 4, availableSlots: 2),
            3,
            BookingTestData.Config,
            Now);

        Assert.Equal("Booking.SlotOutOfRange", belowMin.FirstError.Code);
        Assert.Equal("Booking.SlotOutOfRange", aboveMax.FirstError.Code);
        Assert.Equal("Booking.SlotOutOfRange", aboveAvailable.FirstError.Code);
    }

    [Fact]
    public void Calculate_WithZeroSlots_ReturnsInvalidSlotCount()
    {
        var result = PricingService.Calculate(Money.Create(1500, "INR").Value, 1, 0, BookingTestData.Config);

        Assert.True(result.IsError);
        Assert.Equal("Booking.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void Calculate_RoundsFeeAndTaxHalfUp()
    {
        var price = Money.Create(101, "INR").Value;
        var config = new PricingConfiguration(0.005m, 0.005m);

        var breakdown = PricingService.Calculate(price, 1, 1, config);

        Assert.False(breakdown.IsError);
        Assert.Equal(1, breakdown.Value.PlatformFee.Amount);
        Assert.Equal(1, breakdown.Value.Tax.Amount);
        Assert.Equal(103, breakdown.Value.Total.Amount);
    }

    [Fact]
    public void BillFactory_CreatesPayOnArrivalBillMatchingQuote()
    {
        var offer = BookingTestData.CreateOffer(priceAmount: 1500);
        var expected = PricingService.Quote(offer, 2, BookingTestData.Config, Now).Value.Breakdown;

        var bill = BillFactory.Create(BillId.CreateUnique(), offer, 2, BookingTestData.Config, Now);

        Assert.False(bill.IsError);
        Assert.Equal("INR", bill.Value.Currency);
        Assert.Equal(expected.Subtotal, bill.Value.Subtotal);
        Assert.Equal(expected.PlatformFee, bill.Value.PlatformFee);
        Assert.Equal(expected.Tax, bill.Value.Tax);
        Assert.Equal(expected.Total, bill.Value.Total);
        Assert.Equal(3, bill.Value.Lines.Count);
        Assert.Equal(PaymentMode.PayOnArrival, bill.Value.PaymentMode);
        Assert.Equal(Now, bill.Value.CalculatedAtUtc);
    }

    [Fact]
    public void Bill_Create_WithNoLines_ReturnsBillLinesRequired()
    {
        var offer = BookingTestData.CreateOffer();
        var basis = PriceBasis.Create(offer.PricePerSlot, offer.PricingVersion, 0.05m, 0.18m).Value;
        var zero = Money.Zero("INR").Value;

        var result = Bill.Create(
            BillId.CreateUnique(), "INR", basis, Array.Empty<BillLine>(), zero, zero, zero, Now);

        Assert.True(result.IsError);
        Assert.Equal("Booking.BillLinesRequired", result.FirstError.Code);
    }

    [Fact]
    public void Bill_Create_WithMixedCurrencies_ReturnsBillCurrencyMismatch()
    {
        var breakdown = CreateBreakdown();
        var basis = PriceBasis.Create(Money.Create(1500, "INR").Value, 1, 0.05m, 0.18m).Value;

        var result = Bill.Create(
            BillId.CreateUnique(),
            "USD",
            basis,
            breakdown.Lines,
            breakdown.Subtotal,
            breakdown.PlatformFee,
            breakdown.Tax,
            Now);

        Assert.True(result.IsError);
        Assert.Equal("Booking.BillCurrencyMismatch", result.FirstError.Code);
    }

    [Fact]
    public void Bill_Create_WhenLinesDoNotSumToTotal_ReturnsBillTotalMismatch()
    {
        var breakdown = CreateBreakdown();
        var basis = PriceBasis.Create(Money.Create(1500, "INR").Value, 1, 0.05m, 0.18m).Value;
        var wrongSeatLine = BillLine.Create(BillLineCode.Seat, "Dinner seats x 2", 2, 1500, null, 3001).Value;
        var lines = new[] { wrongSeatLine, breakdown.Lines[1], breakdown.Lines[2] };

        var result = Bill.Create(
            BillId.CreateUnique(),
            "INR",
            basis,
            lines,
            breakdown.Subtotal,
            breakdown.PlatformFee,
            breakdown.Tax,
            Now);

        Assert.True(result.IsError);
        Assert.Equal("Booking.BillTotalMismatch", result.FirstError.Code);
    }

    [Fact]
    public void Bill_AddLateCancellationNote_IsIdempotentAndDoesNotChangeAmounts()
    {
        var bill = BookingTestData.CreateBill(BookingTestData.CreateOffer(), 2);
        var total = bill.Total;
        var lineCount = bill.Lines.Count;

        var first = bill.AddLateCancellationNote("Late cancellation — settled offline on arrival.");
        var second = bill.AddLateCancellationNote("Late cancellation — settled offline on arrival.");

        Assert.False(first.IsError);
        Assert.False(second.IsError);
        Assert.Equal(lineCount + 1, bill.Lines.Count);
        Assert.Equal(
            "Late cancellation — settled offline on arrival.",
            Assert.Single(bill.Lines, line => line.Code == BillLineCode.LateCancellationNote).Description);
        Assert.Equal(0, bill.Lines.Single(line => line.Code == BillLineCode.LateCancellationNote).Amount);
        Assert.Equal(total, bill.Total);
    }

    [Fact]
    public void BillLine_Create_TrimsDescriptionAndValidatesQuantityAndAmount()
    {
        var valid = BillLine.Create(BillLineCode.Seat, "  Dinner seats  ", 2, 1500, null, 3000);

        Assert.False(valid.IsError);
        Assert.Equal("Dinner seats", valid.Value.Description);

        Assert.Equal("Booking.Invalid", BillLine.Create(BillLineCode.Seat, " ", 1, null, null, 0).FirstError.Code);
        Assert.Equal("Booking.Invalid", BillLine.Create(BillLineCode.Seat, "Seats", 0, null, null, 0).FirstError.Code);
        Assert.Equal("Booking.Invalid", BillLine.Create(BillLineCode.Seat, "Seats", 1, null, null, -1).FirstError.Code);
    }

    private static PriceBreakdown CreateBreakdown() =>
        PricingService.Calculate(
            Money.Create(1500, "INR").Value,
            1,
            2,
            BookingTestData.Config).Value;
}
