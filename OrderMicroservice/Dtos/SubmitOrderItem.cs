namespace OrderMicroservice.Dtos;

public record SubmitOrderItem(
    string Sku,
    int Quantity
);