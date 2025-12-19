using Microsoft.EntityFrameworkCore;
using OrderMicroservice.Domain.Entities;
using OrderMicroservice.Services;
using Xunit;
using Assert = NUnit.Framework.Assert;

namespace OrderMicroservice.Tests.Services;

public class InventoryServiceTests
{
    [Fact]
    public async Task GetAllAsync_returns_items_sorted_by_sku()
    {
        await using var db = TestDb.CreateContext(nameof(GetAllAsync_returns_items_sorted_by_sku));
        db.InventoryItems.AddRange(
            new InventoryItem { Sku = "B", Name = "B", UnitPrice = 2m, AvailableQuantity = 2 },
            new InventoryItem { Sku = "A", Name = "A", UnitPrice = 1m, AvailableQuantity = 1 }
        );
        await db.SaveChangesAsync();

        var svc = new InventoryService(db);

        var items = await svc.GetAllAsync(CancellationToken.None);

        Assert.That(items.Count, Is.EqualTo(2));
        Assert.That(items[0].Sku, Is.EqualTo("A"));
        Assert.That(items[1].Sku, Is.EqualTo("B"));
    }

    [Fact]
    public async Task GetUnitPricesAsync_returns_case_insensitive_map()
    {
        await using var db = TestDb.CreateContext(nameof(GetUnitPricesAsync_returns_case_insensitive_map));
        db.InventoryItems.Add(new InventoryItem { Sku = "SKU1", Name = "X", UnitPrice = 10m, AvailableQuantity = 5 });
        await db.SaveChangesAsync();

        var svc = new InventoryService(db);

        var map = await svc.GetUnitPricesAsync(new[] { "SKU1" }, CancellationToken.None);

        Assert.True(map.ContainsKey("SKU1"));
        Assert.That(map["sKu1"], Is.EqualTo(10m));
    }
    
    [Fact]
    public async Task ReserveAsync_decrements_quantity()
    {
        await using var db = TestDb.CreateContext(nameof(ReserveAsync_decrements_quantity));
        db.InventoryItems.Add(new InventoryItem { Sku = "SKU1", Name = "X", UnitPrice = 10m, AvailableQuantity = 5 });
        await db.SaveChangesAsync();

        var svc = new InventoryService(db);

        await svc.ReserveAsync(new[] { ("SKU1", 2) }, CancellationToken.None);

        var row = await db.InventoryItems.FirstAsync(x => x.Sku == "SKU1");
        Assert.That(row.AvailableQuantity, Is.EqualTo(3));
    }

    [Fact]
    public async Task ReserveAsync_throws_when_insufficient_stock()
    {
        await using var db = TestDb.CreateContext(nameof(ReserveAsync_throws_when_insufficient_stock));
        db.InventoryItems.Add(new InventoryItem { Sku = "SKU1", Name = "X", UnitPrice = 10m, AvailableQuantity = 1 });
        await db.SaveChangesAsync();

        var svc = new InventoryService(db);

        Assert.ThrowsAsync<InvalidOperationException>(() =>
             svc.ReserveAsync(new[] { ("SKU1", 2) }, CancellationToken.None));
    }
}