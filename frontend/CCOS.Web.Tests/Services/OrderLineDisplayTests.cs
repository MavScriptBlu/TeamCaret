using CCOS.Web.Services;

namespace CCOS.Web.Tests.Services;

public sealed class OrderLineDisplayTests
{
    [Fact]
    public void Ticket_line_name_includes_event_and_ticket_type()
    {
        Assert.Equal("Capture the Flag Night – General", OrderLineDisplay.FormatName("General", "Capture the Flag Night"));
    }

    [Fact]
    public void Merchandise_line_name_stays_unchanged()
    {
        Assert.Equal("Club Hoodie", OrderLineDisplay.FormatName("Club Hoodie", null));
    }
}
