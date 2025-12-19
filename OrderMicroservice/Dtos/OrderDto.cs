namespace OrderMicroservice.Dtos;

public record OrderDto(
    Guid Id,
    string CustomerId,
    decimal TotalAmount,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ProcessedAt,
    string? FailureReason,
    List<OrderItemDto> Items
);