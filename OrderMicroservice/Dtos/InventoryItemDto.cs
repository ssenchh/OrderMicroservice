namespace OrderMicroservice.Dtos;

public record InventoryItemDto(
    string Sku,
    string Name,
    decimal UnitPrice,
    int AvailableQuantity
);