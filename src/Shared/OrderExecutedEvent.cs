namespace Shared.Events;

public class OrderExecutedEvent
{
    public Guid OrderId { get; set; }
    public string ClientId { get; set; } = string.Empty;
    public string Ticker { get; set; } = string.Empty;
    public string Side { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal ExecutedPrice { get; set; }
    public DateTime ExecutedAt { get; set; }
}