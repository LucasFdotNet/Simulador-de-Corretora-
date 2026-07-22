namespace Shared.Events;

public class OrderSubmittedEvent
{
    public Guid OrderId { get; set; }
    public string ClientId { get; set; } = string.Empty;
    public string Ticker { get; set; } = string.Empty; // Ex: PETR4, VALE3
    public string Side { get; set; } = string.Empty;   // "BUY" ou "SELL"
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public DateTime CreatedAt { get; set; }
}