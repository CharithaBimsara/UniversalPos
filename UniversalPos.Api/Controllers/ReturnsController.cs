namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReturnsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ReturnsController(ApplicationDbContext context)
    {
        _context = context;
    }

    private Guid? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
    }

    [HttpGet]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<IEnumerable<ReturnDto>>> GetReturns(
        [FromQuery] Guid? branchId,
        [FromQuery] ReturnStatus? status,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var query = _context.Returns
            .Include(r => r.Order)
            .Include(r => r.Customer)
            .Include(r => r.ProcessedBy)
            .Include(r => r.Items)
                .ThenInclude(i => i.Product)
            .AsQueryable();

        if (branchId.HasValue)
            query = query.Where(r => r.BranchId == branchId.Value);
        if (status.HasValue)
            query = query.Where(r => r.Status == status.Value);
        if (fromDate.HasValue)
            query = query.Where(r => r.ReturnDate >= fromDate.Value);
        if (toDate.HasValue)
            query = query.Where(r => r.ReturnDate <= toDate.Value);

        var returns = await query.OrderByDescending(r => r.ReturnDate).ToListAsync();
        return Ok(returns.Select(r => r.ToDto()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ReturnDto>> GetReturn(Guid id)
    {
        var returnEntity = await _context.Returns
            .Include(r => r.Order)
            .Include(r => r.Customer)
            .Include(r => r.ProcessedBy)
            .Include(r => r.Items)
                .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (returnEntity == null) return NotFound();
        return Ok(returnEntity.ToDto());
    }

    /// <summary>
    /// Create a new return request
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<ReturnDto>> CreateReturn(CreateReturnRequest request)
    {
        var userId = GetCurrentUserId();
        
        // Validate order exists
        var order = await _context.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == request.OrderId);
            
        if (order == null)
            return NotFound(new { message = "Order not found" });

        // Generate return number
        var today = DateTime.UtcNow.Date;
        var returnCount = await _context.Returns.CountAsync(r => r.CreatedAt >= today);
        var returnNumber = $"RET{today:yyyyMMdd}-{(returnCount + 1):D4}";

        var returnEntity = new Return
        {
            ReturnNumber = returnNumber,
            ReturnDate = DateTime.UtcNow,
            Status = ReturnStatus.Pending,
            Type = Enum.Parse<ReturnType>(request.Type, true),
            Reason = request.Reason,
            Notes = request.Notes,
            RestockItems = request.RestockItems ?? true,
            OrderId = request.OrderId,
            BranchId = order.BranchId,
            CustomerId = order.CustomerId,
            ProcessedByUserId = userId
        };

        // Add items
        decimal totalAmount = 0;
        foreach (var item in request.Items)
        {
            var orderItem = order.Items.FirstOrDefault(oi => oi.Id == item.OrderItemId);
            if (orderItem == null)
                return BadRequest(new { message = $"Order item {item.OrderItemId} not found" });

            if (item.Quantity > orderItem.Qty)
                return BadRequest(new { message = $"Return quantity exceeds ordered quantity for item" });

            var returnItem = new ReturnItem
            {
                OrderItemId = item.OrderItemId,
                ProductId = orderItem.Variant?.ProductId ?? Guid.Empty,
                VariantId = orderItem.VariantId,
                Quantity = item.Quantity,
                UnitPrice = orderItem.Price,
                TotalAmount = item.Quantity * orderItem.Price,
                Reason = item.Reason,
                Condition = Enum.Parse<ItemCondition>(item.Condition ?? "Good", true)
            };
            
            totalAmount += returnItem.TotalAmount;
            returnEntity.Items.Add(returnItem);
        }

        returnEntity.TotalAmount = totalAmount;
        
        _context.Returns.Add(returnEntity);
        await _context.SaveChangesAsync();

        // Reload with includes
        return CreatedAtAction(nameof(GetReturn), new { id = returnEntity.Id }, returnEntity.ToDto());
    }

    /// <summary>
    /// Approve a return
    /// </summary>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<ReturnDto>> ApproveReturn(Guid id, ApproveReturnRequest request)
    {
        var userId = GetCurrentUserId();
        
        var returnEntity = await _context.Returns
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (returnEntity == null) return NotFound();
        if (returnEntity.Status != ReturnStatus.Pending)
            return BadRequest(new { message = "Return is not pending approval" });

        returnEntity.Status = ReturnStatus.Approved;
        returnEntity.RefundedAmount = request.RefundAmount ?? returnEntity.TotalAmount;
        returnEntity.ProcessedByUserId = userId;

        // Restock items if requested
        if (returnEntity.RestockItems)
        {
            foreach (var item in returnEntity.Items)
            {
                if (item.Condition == ItemCondition.Good || item.Condition == ItemCondition.Opened)
                {
                    var stock = await _context.Stocks
                        .FirstOrDefaultAsync(s => s.VariantId == item.VariantId && s.BranchId == returnEntity.BranchId);
                    
                    if (stock != null)
                    {
                        stock.Quantity += item.Quantity;
                    }
                }
            }
        }

        returnEntity.Status = ReturnStatus.Completed;
        await _context.SaveChangesAsync();

        return Ok(returnEntity.ToDto());
    }

    /// <summary>
    /// Reject a return
    /// </summary>
    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<ReturnDto>> RejectReturn(Guid id, RejectReturnRequest request)
    {
        var userId = GetCurrentUserId();
        
        var returnEntity = await _context.Returns.FindAsync(id);
        if (returnEntity == null) return NotFound();
        if (returnEntity.Status != ReturnStatus.Pending)
            return BadRequest(new { message = "Return is not pending approval" });

        returnEntity.Status = ReturnStatus.Rejected;
        returnEntity.Notes = request.Reason;
        returnEntity.ProcessedByUserId = userId;

        await _context.SaveChangesAsync();
        return Ok(returnEntity.ToDto());
    }
}

// DTOs
public record ReturnDto(
    Guid Id,
    string ReturnNumber,
    DateTime ReturnDate,
    string Status,
    string Type,
    string Reason,
    string? Notes,
    decimal TotalAmount,
    decimal RefundedAmount,
    bool RestockItems,
    string? OrderNumber,
    string? CustomerName,
    string? ProcessedByName,
    List<ReturnItemDto> Items,
    DateTime CreatedAt
);

public record ReturnItemDto(
    Guid Id,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal TotalAmount,
    string? Reason,
    string Condition
);

public record CreateReturnRequest(
    Guid OrderId,
    string Type, // Refund, Exchange, StoreCredit
    string Reason,
    string? Notes,
    bool? RestockItems,
    List<CreateReturnItemRequest> Items
);

public record CreateReturnItemRequest(
    Guid OrderItemId,
    int Quantity,
    string? Reason,
    string? Condition // Good, Damaged, Defective, Opened, Expired
);

public record ApproveReturnRequest(
    decimal? RefundAmount,
    string? Notes
);

public record RejectReturnRequest(
    string Reason
);

public static class ReturnExtensions
{
    public static ReturnDto ToDto(this Return r) => new(
        r.Id,
        r.ReturnNumber,
        r.ReturnDate,
        r.Status.ToString(),
        r.Type.ToString(),
        r.Reason,
        r.Notes,
        r.TotalAmount,
        r.RefundedAmount,
        r.RestockItems,
        r.Order?.OrderNumber,
        r.Customer?.Name,
        r.ProcessedBy?.Name,
        r.Items.Select(i => i.ToDto()).ToList(),
        r.CreatedAt
    );

    public static ReturnItemDto ToDto(this ReturnItem i) => new(
        i.Id,
        i.Product?.Name ?? "Unknown",
        i.Quantity,
        i.UnitPrice,
        i.TotalAmount,
        i.Reason,
        i.Condition.ToString()
    );
}
