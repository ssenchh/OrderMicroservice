using Microsoft.AspNetCore.Mvc;
using Moq;
using OrderMicroservice.Controllers;
using OrderMicroservice.Dtos;
using OrderMicroservice.Services.Interfaces;
using Xunit;
using Assert = NUnit.Framework.Assert;

namespace OrderMicroservice.Tests.Controllers;

public class InventoryControllerTests
{
    [Fact]
    public async Task Get_returns_Ok_with_items()
    {
        var svc = new Mock<IInventoryService>();
        svc.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<InventoryItemDto>
            {
                new("SKU1", "Item 1", 10m, 5)
            });

        var controller = new InventoryController(svc.Object);

        var result = await controller.Get(CancellationToken.None);

        var ok = result as OkObjectResult;
        Assert.NotNull(ok);

        var items = ok!.Value as List<InventoryItemDto>;
        Assert.NotNull(items);
        Assert.That(items!.Count, Is.EqualTo(1));
    }
}