using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using OrderMicroservice.Controllers;
using OrderMicroservice.Domain.Enums;
using OrderMicroservice.Dtos;
using OrderMicroservice.Services.Interfaces;
using Xunit;
using Assert = NUnit.Framework.Assert;

namespace OrderMicroservice.Tests.Controllers;

public class OrderControllerTests
{
    [Fact]
    public async Task Create_returns_Accepted_with_order_info()
    {
        var orderSvc = new Mock<IOrderService>();
        var logger = new Mock<ILogger<OrdersController>>();

        var request = new SubmitOrderRequest("C1", [new SubmitOrderItem("SKU1", 2)]);

        orderSvc.Setup(x => x.SubmitOrderAsync(request, "k1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SubmitOrderResult(Guid.NewGuid(), OrderStatus.Pending));

        var controller = new OrdersController(orderSvc.Object, logger.Object);

        var result = await controller.Create(request, "k1", CancellationToken.None);

        var ok = result as AcceptedResult;
        Assert.NotNull(ok);
    }

    [Fact]
    public async Task Create_returns_BadRequest_on_ArgumentException()
    {
        var orderSvc = new Mock<IOrderService>();
        var logger = new Mock<ILogger<OrdersController>>();

        var request = new SubmitOrderRequest("", new List<SubmitOrderItem>());

        orderSvc.Setup(x => x.SubmitOrderAsync(It.IsAny<SubmitOrderRequest>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new ArgumentException("CustomerId is required."));

        var controller = new OrdersController(orderSvc.Object, logger.Object);

        var result = await controller.Create(request, null, CancellationToken.None);

        var ok = result as BadRequestObjectResult;
        Assert.NotNull(ok);
    }

    [Fact]
    public async Task Get_returns_NotFound_when_missing()
    {
        var orderSvc = new Mock<IOrderService>();
        var logger = new Mock<ILogger<OrdersController>>();

        orderSvc.Setup(x => x.GetOrderAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((OrderDto?)null);

        var controller = new OrdersController(orderSvc.Object, logger.Object);

        var result = await controller.Get(Guid.NewGuid(), CancellationToken.None);

        var ok = result as NotFoundResult;
        Assert.NotNull(ok);
    }

    [Fact]
    public async Task Get_returns_Ok_when_found()
    {
        var orderSvc = new Mock<IOrderService>();
        var logger = new Mock<ILogger<OrdersController>>();

        var dto = new OrderDto(
            Guid.NewGuid(),
            "C1",
            20m,
            "Pending",
            DateTimeOffset.UtcNow,
            null,
            null,
            new List<OrderItemDto> { new("SKU1", 2, 10m, 20m) }
        );

        orderSvc.Setup(x => x.GetOrderAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(dto);

        var controller = new OrdersController(orderSvc.Object, logger.Object);

        var result = await controller.Get(dto.Id, CancellationToken.None);

        var ok = result as OkObjectResult;
        Assert.NotNull(ok);
        
        Assert.That(ok.Value, Is.EqualTo(dto));
    }
}