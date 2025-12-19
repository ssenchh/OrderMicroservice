using OrderMicroservice.Domain.Entities;

namespace OrderMicroservice.Data.Seeders;

public static class InventorySeeder
{
    public static IEnumerable<InventoryItem> Data()
    {
        return new List<InventoryItem>()
        {
            new()
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Sku = "SKU-001",
                Name = "Sample Item A",
                UnitPrice = 9.99m,
                AvailableQuantity = 100,
                ReservedQuantity = 0,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            },
            new()
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Sku = "SKU-002",
                Name = "Sample Item B",
                UnitPrice = 19.99m,
                AvailableQuantity = 50,
                ReservedQuantity = 0,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            }
        };
    }
}