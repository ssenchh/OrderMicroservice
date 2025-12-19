namespace OrderMicroservice.Domain.Entities;

public class InventoryItem
{
    public Guid Id { get; set; }

    public string Sku { get; set; } = default!;
    public string Name { get; set; } = default!;

    public decimal UnitPrice { get; set; }

    public int AvailableQuantity { get; set; }
    public int ReservedQuantity { get; set; }


    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}