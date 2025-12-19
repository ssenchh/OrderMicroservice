namespace OrderMicroservice.Dtos;

public record OrderItemDto(
    string Sku,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal
);