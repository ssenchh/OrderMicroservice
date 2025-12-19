using Microsoft.Extensions.Logging;
using Moq;
using OrderMicroservice.Domain.Entities;
using OrderMicroservice.Domain.Enums;
using OrderMicroservice.Dtos;
using OrderMicroservice.Services;
using OrderMicroservice.Services.Interfaces;
using Xunit;
using Assert = NUnit.Framework.Assert;

namespace OrderMicroservice.Tests.Services;

public class OrderServiceTests
{
    [Fact]
    public async Task SubmitOrderAsync_throws_when_customer_missing()
    {
        await using var db = TestDb.CreateContext(nameof(SubmitOrderAsync_throws_when_customer_missing));

        var inventory = new Mock<IInventoryService>();
        var queue = new Mock<IOrderQueue>();
        var logger = new Mock<ILogger<OrderService>>();

        var svc = new OrderService(db, inventory.Object, queue.Object, logger.Object);

        var ex = Assert.ThrowsAsync<ArgumentException>(() =>
            svc.SubmitOrderAsync(new SubmitOrderRequest("", [new SubmitOrderItem("SKU1", 1)]),
                null, 
                CancellationToken.None));

        Assert.That(ex.Message.Contains("CustomerId is required"));
    }
    
    [Fact]
    public async Task SubmitOrderAsync_creates_order_and_enqueues()
    {
        await using var db = TestDb.CreateContext(nameof(SubmitOrderAsync_creates_order_and_enqueues));

        var inventory = new Mock<IInventoryService>();
        inventory.Setup(x => x.GetUnitPricesAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
            {
                ["SKU1"] = 10m
            });

        var queue = new Mock<IOrderQueue>();
        var logger = new Mock<ILogger<OrderService>>();

        var svc = new OrderService(db, inventory.Object, queue.Object, logger.Object);

        var result = await svc.SubmitOrderAsync(new SubmitOrderRequest("C1", [new SubmitOrderItem("SKU1", 2)]),
            "idem-1", CancellationToken.None);

        Assert.True(result.OrderId != Guid.Empty);
        Assert.True(result.Status == OrderStatus.Pending);

        Assert.True(db.Orders.Count() == 1);

        queue.Verify(
            q => q.EnqueueAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }
    
    [Fact]
    public async Task SubmitOrderAsync_returns_existing_order_when_idempotent()
    {
        await using var db = TestDb.CreateContext(nameof(SubmitOrderAsync_returns_existing_order_when_idempotent));

        var existing = new Order
        {
            CustomerId = "C1",
            IdempotencyKey = "idem-1",
            Status = OrderStatus.Pending,
            TotalAmount = 10m,
            CreatedAt = DateTimeOffset.UtcNow,
            Items = new List<OrderItem> { new() { Sku = "SKU1", Quantity = 1, UnitPrice = 10m } }
        };
        db.Orders.Add(existing);
        await db.SaveChangesAsync();

        var inventory = new Mock<IInventoryService>();
        var queue = new Mock<IOrderQueue>();
        var logger = new Mock<ILogger<OrderService>>();

        var svc = new OrderService(db, inventory.Object, queue.Object, logger.Object);

        var result = await svc.SubmitOrderAsync(new SubmitOrderRequest("C1", [new SubmitOrderItem("SKU1", 99)]),
            "idem-1", CancellationToken.None);

        Assert.True(result.OrderId == existing.Id);
        Assert.True(result.Status == existing.Status);

        Assert.True(db.Orders.Count() == 1);

        queue.Verify(
            q => q.EnqueueAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
    
    [Fact]
    public async Task SubmitOrderAsync_throws_on_unknown_sku()
    {
        await using var db = TestDb.CreateContext(nameof(SubmitOrderAsync_throws_on_unknown_sku));

        var inventory = new Mock<IInventoryService>();
        inventory.Setup(x => x.GetUnitPricesAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase));

        var queue = new Mock<IOrderQueue>();
        var logger = new Mock<ILogger<OrderService>>();

        var svc = new OrderService(db, inventory.Object, queue.Object, logger.Object);

        var ex = Assert.ThrowsAsync<ArgumentException>(() =>
            svc.SubmitOrderAsync(new SubmitOrderRequest("C1", [new SubmitOrderItem("No", 1)]),
                null, CancellationToken.None));

        Assert.That(ex.Message.Contains("Unknown SKU"));
    }
}