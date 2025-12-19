using Microsoft.AspNetCore.Mvc;
using OrderMicroservice.Services.Interfaces;

namespace OrderMicroservice.Controllers;

[ApiController]
[Route("[controller]")]
public class InventoryController(IInventoryService inventoryService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var items = await inventoryService.GetAllAsync(ct);
        return Ok(items);
    }
}