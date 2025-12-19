using Microsoft.EntityFrameworkCore;
using OrderMicroservice.Data;
using OrderMicroservice.Dtos;
using OrderMicroservice.Services.Interfaces;

namespace OrderMicroservice.Services;

public class InventoryService(AppDbContext db) : IInventoryService
{
    public async Task<IReadOnlyList<InventoryItemDto>> GetAllAsync(CancellationToken ct)
    {
        return await db.InventoryItems
            .AsNoTracking()
            .OrderBy(x => x.Sku)
            .Select(x => new InventoryItemDto(x.Sku, x.Name, x.UnitPrice, x.AvailableQuantity))
            .ToListAsync(ct);
    }
    
    public async Task<Dictionary<string, decimal>> GetUnitPricesAsync(IEnumerable<string> skus, CancellationToken ct)
    {
        var normalized = skus
            .Select(s => (s ?? "").Trim())
            .Where(s => s.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var rows = await db.InventoryItems
            .AsNoTracking()
            .Where(x => normalized.Contains(x.Sku))
            .Select(x => new { x.Sku, x.UnitPrice })
            .ToListAsync(ct);

        return rows.ToDictionary(x => x.Sku, x => x.UnitPrice, StringComparer.OrdinalIgnoreCase);
    }
    
    public async Task ReserveAsync(IEnumerable<(string sku, int qty)> items, CancellationToken ct)
    {
        var normalized = items
            .GroupBy(x => x.sku.Trim())
            .Select(g => (sku: g.Key, qty: g.Sum(x => x.qty)))
            .ToList();

        if (normalized.Count == 0)
            throw new InvalidOperationException("No items to reserve.");

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        foreach (var (sku, qty) in normalized)
        {
            if (qty <= 0)
                throw new InvalidOperationException($"Invalid quantity for SKU {sku}.");

            var inv = await db.InventoryItems.SingleOrDefaultAsync(x => x.Sku == sku, ct);
            if (inv is null)
                throw new InvalidOperationException($"SKU not found in inventory: {sku}");

            if (inv.AvailableQuantity < qty)
                throw new InvalidOperationException($"Insufficient stock for SKU {sku}. Requested={qty}, Available={inv.AvailableQuantity}");

            inv.AvailableQuantity -= qty;
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}