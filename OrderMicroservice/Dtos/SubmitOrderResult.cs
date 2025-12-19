using OrderMicroservice.Domain.Enums;

namespace OrderMicroservice.Dtos;

public record SubmitOrderResult(Guid OrderId, OrderStatus Status);