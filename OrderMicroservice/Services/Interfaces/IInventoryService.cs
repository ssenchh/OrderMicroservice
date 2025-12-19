using OrderMicroservice.Dtos;

namespace OrderMicroservice.Services.Interfaces;

public interface IInventoryService
{
    Task ReserveAsync(IEnumerable<(string sku, int qty)> items, CancellationToken ct);
    Task<IReadOnlyList<InventoryItemDto>> GetAllAsync(CancellationToken ct);
    Task<Dictionary<string, decimal>> GetUnitPricesAsync(IEnumerable<string> skus, CancellationToken ct);
}