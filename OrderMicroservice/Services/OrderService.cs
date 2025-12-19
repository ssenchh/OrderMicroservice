using System.Diagnostics.Metrics;
using Microsoft.EntityFrameworkCore;
using OrderMicroservice.Data;
using OrderMicroservice.Domain.Entities;
using OrderMicroservice.Domain.Enums;
using OrderMicroservice.Dtos;
using OrderMicroservice.Services.Interfaces;

namespace OrderMicroservice.Services;

public class OrderService(
    AppDbContext db,
    IInventoryService inventory,
    IOrderQueue queue,
    ILogger<OrderService> logger)
    : IOrderService
{
    private static readonly Meter Meter = new("OrderService");
    private static readonly Counter<long> ProcessedOrdersCounter =
        Meter.CreateCounter<long>("orders_processed_total");

    public async Task<OrderDto?> GetOrderAsync(Guid orderId, CancellationToken ct)
    {
        var order = await db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .SingleOrDefaultAsync(o => o.Id == orderId, ct);

        if (order is null) return null;

        return new OrderDto(
            order.Id,
            order.CustomerId,
            order.TotalAmount,
            order.Status.ToString(),
            order.CreatedAt,
            order.ProcessedAt,
            order.FailureReason,
            order.Items.Select(i => new OrderItemDto(
                i.Sku, i.Quantity, i.UnitPrice, i.Quantity * i.UnitPrice
            )).ToList()
        );
    }
    
    public async Task<SubmitOrderResult> SubmitOrderAsync(SubmitOrderRequest request,string? idempotencyKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerId))
            throw new ArgumentException("CustomerId is required.");

        if (request.Items is null || request.Items.Count == 0)
            throw new ArgumentException("At least one item is required.");

        var items = request.Items
            .Select(i => new { Sku = (i.Sku ?? "").Trim(), i.Quantity })
            .ToList();

        if (items.Any(i => i.Sku.Length == 0))
            throw new ArgumentException("All items must have a non-empty SKU.");

        if (items.Any(i => i.Quantity <= 0))
            throw new ArgumentException("All quantities must be > 0.");
        
        idempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey)
            ? null
            : idempotencyKey.Trim();

        if (idempotencyKey is { Length: > 128 })
            throw new ArgumentException("Idempotency-Key is too long (max 128 chars).");

        if (idempotencyKey is not null)
        {
            var existing = await db.Orders
                .AsNoTracking()
                .Where(o => o.CustomerId == request.CustomerId && o.IdempotencyKey == idempotencyKey)
                .Select(o => new { o.Id, o.Status })
                .SingleOrDefaultAsync(ct);

            if (existing is not null)
            {
                return new SubmitOrderResult(existing.Id, existing.Status);
            }
        }

        var grouped = items
            .GroupBy(x => x.Sku, StringComparer.OrdinalIgnoreCase)
            .Select(g => new { Sku = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToList();

        var priceMap = await inventory.GetUnitPricesAsync(grouped.Select(x => x.Sku), ct);

        var missing = grouped.Where(x => !priceMap.ContainsKey(x.Sku)).Select(x => x.Sku).ToList();
        if (missing.Count > 0)
            throw new ArgumentException($"Unknown SKU(s): {string.Join(", ", missing)}");

        var orderItems = grouped.Select(x =>
        {
            var unitPrice = priceMap[x.Sku];
            return new OrderItem
            {
                Sku = x.Sku,
                Quantity = x.Quantity,
                UnitPrice = unitPrice
            };
        }).ToList();

        var total = orderItems.Sum(i => i.Quantity * i.UnitPrice);

        var order = new Order
        {
            CustomerId = request.CustomerId.Trim(),
            TotalAmount = total,
            Status = OrderStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow,
            IdempotencyKey = idempotencyKey,
            Items = orderItems
        };

        db.Orders.Add(order);
        
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            if (idempotencyKey is null)
                throw;

            var existing = await db.Orders
                .AsNoTracking()
                .Where(o => o.CustomerId == request.CustomerId && o.IdempotencyKey == idempotencyKey)
                .Select(o => new { o.Id, o.Status })
                .SingleAsync(ct);

            return new SubmitOrderResult(existing.Id, existing.Status);
        }

        await queue.EnqueueAsync(order.Id, ct);

        logger.LogInformation("Order submitted: {OrderId} for customer {CustomerId}", order.Id, order.CustomerId);
        return new SubmitOrderResult(order.Id, order.Status);
    }

    public async Task ProcessOrderAsync(Guid orderId, CancellationToken ct)
    {
        var order = await db.Orders
            .Include(o => o.Items)
            .SingleOrDefaultAsync(o => o.Id == orderId, ct);

        if (order is null)
        {
            logger.LogWarning("Order not found: {OrderId}", orderId);
            return;
        }

        if (order.Status == OrderStatus.Processed)
        {
            logger.LogInformation("Order already processed: {OrderId}", orderId);
            return;
        }

        try
        {
            if (order.Items.Count == 0)
                throw new InvalidOperationException("Order has no items.");

            await inventory.ReserveAsync(
                order.Items.Select(i => (i.Sku, i.Quantity)),
                ct
            );

            // Simulate business logic
            await Task.Delay(TimeSpan.FromMilliseconds(300), ct);

            order.Status = OrderStatus.Processed;
            order.ProcessedAt = DateTimeOffset.UtcNow;
            order.FailureReason = null;

            await db.SaveChangesAsync(ct);

            ProcessedOrdersCounter.Add(1);
            logger.LogInformation("Order processed: {OrderId}", orderId);
        }
        catch (Exception ex)
        {
            order.Status = OrderStatus.Failed;
            order.FailureReason = ex.Message;

            await db.SaveChangesAsync(ct);

            logger.LogError(ex, "Order processing failed: {OrderId}", orderId);
        }
    }
    
    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
        => ex.InnerException is Npgsql.PostgresException { SqlState: "23505" };
}