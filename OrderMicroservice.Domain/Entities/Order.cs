using OrderMicroservice.Domain.Enums;

namespace OrderMicroservice.Domain.Entities;

public class Order
{
    public Guid Id { get; set; }

    public string CustomerId { get; set; } = default!;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "USD";

    public DateTimeOffset? ProcessedAt { get; set; }
    public string? FailureReason { get; set; }

    public string? IdempotencyKey { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}