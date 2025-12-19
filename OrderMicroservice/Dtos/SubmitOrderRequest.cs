namespace OrderMicroservice.Dtos;

public record SubmitOrderRequest(
    string CustomerId,
    List<SubmitOrderItem> Items
);