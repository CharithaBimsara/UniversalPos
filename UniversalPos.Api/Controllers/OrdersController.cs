namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversalPos.Api.DTOs;
using UniversalPos.Application.Interfaces;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;

    public OrdersController(ApplicationDbContext context, ICurrentTenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    /// <summary>
    /// Get all orders for the current tenant
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<OrderResponse>>> GetOrders()
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var orders = await _context.Orders
            .Include(o => o.Branch)
            .Include(o => o.Customer)
            .Include(o => o.Items)
                .ThenInclude(i => i.Variant)
                    .ThenInclude(v => v.Product)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrderResponse(
                o.Id,
                o.TenantId,
                o.BranchId,
                o.Branch.Name,
                o.CustomerId,
                o.Customer != null ? o.Customer.Name : null,
                o.OrderNumber,
                o.TotalAmount,
                o.PaymentMethod,
                o.Status,
                o.CreatedAt,
                o.Items.Select(i => new OrderItemResponse(
                    i.Id,
                    i.VariantId,
                    i.Variant.VariantName,
                    i.Variant.Product.Name,
                    i.Qty,
                    i.Price,
                    i.Total)).ToList()))
            .ToListAsync();

        return Ok(orders);
    }

    /// <summary>
    /// Get orders by branch
    /// </summary>
    [HttpGet("branch/{branchId:guid}")]
    public async Task<ActionResult<IEnumerable<OrderResponse>>> GetOrdersByBranch(Guid branchId)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var orders = await _context.Orders
            .Include(o => o.Branch)
            .Include(o => o.Customer)
            .Include(o => o.Items)
                .ThenInclude(i => i.Variant)
                    .ThenInclude(v => v.Product)
            .Where(o => o.BranchId == branchId)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrderResponse(
                o.Id,
                o.TenantId,
                o.BranchId,
                o.Branch.Name,
                o.CustomerId,
                o.Customer != null ? o.Customer.Name : null,
                o.OrderNumber,
                o.TotalAmount,
                o.PaymentMethod,
                o.Status,
                o.CreatedAt,
                o.Items.Select(i => new OrderItemResponse(
                    i.Id,
                    i.VariantId,
                    i.Variant.VariantName,
                    i.Variant.Product.Name,
                    i.Qty,
                    i.Price,
                    i.Total)).ToList()))
            .ToListAsync();

        return Ok(orders);
    }

    /// <summary>
    /// Get a specific order by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderResponse>> GetOrder(Guid id)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var order = await _context.Orders
            .Include(o => o.Branch)
            .Include(o => o.Customer)
            .Include(o => o.Items)
                .ThenInclude(i => i.Variant)
                    .ThenInclude(v => v.Product)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
            return NotFound();

        return Ok(new OrderResponse(
            order.Id,
            order.TenantId,
            order.BranchId,
            order.Branch.Name,
            order.CustomerId,
            order.Customer?.Name,
            order.OrderNumber,
            order.TotalAmount,
            order.PaymentMethod,
            order.Status,
            order.CreatedAt,
            order.Items.Select(i => new OrderItemResponse(
                i.Id,
                i.VariantId,
                i.Variant.VariantName,
                i.Variant.Product.Name,
                i.Qty,
                i.Price,
                i.Total)).ToList()));
    }

    /// <summary>
    /// Get order by order number
    /// </summary>
    [HttpGet("number/{orderNumber}")]
    public async Task<ActionResult<OrderResponse>> GetOrderByNumber(string orderNumber)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var order = await _context.Orders
            .Include(o => o.Branch)
            .Include(o => o.Customer)
            .Include(o => o.Items)
                .ThenInclude(i => i.Variant)
                    .ThenInclude(v => v.Product)
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);

        if (order == null)
            return NotFound();

        return Ok(new OrderResponse(
            order.Id,
            order.TenantId,
            order.BranchId,
            order.Branch.Name,
            order.CustomerId,
            order.Customer?.Name,
            order.OrderNumber,
            order.TotalAmount,
            order.PaymentMethod,
            order.Status,
            order.CreatedAt,
            order.Items.Select(i => new OrderItemResponse(
                i.Id,
                i.VariantId,
                i.Variant.VariantName,
                i.Variant.Product.Name,
                i.Qty,
                i.Price,
                i.Total)).ToList()));
    }

    /// <summary>
    /// Create a new order
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<OrderResponse>> CreateOrder(CreateOrderRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        // Verify branch exists
        var branch = await _context.Branches.FindAsync(request.BranchId);
        if (branch == null)
            return BadRequest("Invalid branch ID");

        // Verify customer exists (if provided)
        Customer? customer = null;
        if (request.CustomerId.HasValue)
        {
            customer = await _context.Customers.FindAsync(request.CustomerId.Value);
            if (customer == null)
                return BadRequest("Invalid customer ID");
        }

        // Validate items
        if (request.Items == null || !request.Items.Any())
            return BadRequest("Order must have at least one item");

        // Generate order number
        var orderCount = await _context.Orders.CountAsync() + 1;
        var orderNumber = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{orderCount:D5}";

        var order = new Order
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantService.TenantId.Value,
            BranchId = request.BranchId,
            CustomerId = request.CustomerId,
            OrderNumber = orderNumber,
            PaymentMethod = request.PaymentMethod,
            Status = "Completed",
            CreatedAt = DateTime.UtcNow
        };

        decimal totalAmount = 0;

        foreach (var itemRequest in request.Items)
        {
            var variant = await _context.ProductVariants
                .Include(v => v.Product)
                .FirstOrDefaultAsync(v => v.Id == itemRequest.VariantId);

            if (variant == null)
                return BadRequest($"Invalid variant ID: {itemRequest.VariantId}");

            var itemTotal = itemRequest.Qty * itemRequest.Price;
            totalAmount += itemTotal;

            order.Items.Add(new OrderItem
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantService.TenantId.Value,
                OrderId = order.Id,
                VariantId = itemRequest.VariantId,
                Qty = itemRequest.Qty,
                Price = itemRequest.Price,
                Total = itemTotal,
                CreatedAt = DateTime.UtcNow
            });

            // Deduct stock
            var stock = await _context.Stocks
                .FirstOrDefaultAsync(s => s.BranchId == request.BranchId && s.VariantId == itemRequest.VariantId);

            if (stock != null)
            {
                stock.Quantity -= itemRequest.Qty;
                if (stock.Quantity < 0)
                    stock.Quantity = 0; // Prevent negative stock
            }
        }

        order.TotalAmount = totalAmount;

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        // Reload with includes for response
        var createdOrder = await _context.Orders
            .Include(o => o.Branch)
            .Include(o => o.Customer)
            .Include(o => o.Items)
                .ThenInclude(i => i.Variant)
                    .ThenInclude(v => v.Product)
            .FirstAsync(o => o.Id == order.Id);

        return CreatedAtAction(
            nameof(GetOrder),
            new { id = order.Id },
            new OrderResponse(
                createdOrder.Id,
                createdOrder.TenantId,
                createdOrder.BranchId,
                createdOrder.Branch.Name,
                createdOrder.CustomerId,
                createdOrder.Customer?.Name,
                createdOrder.OrderNumber,
                createdOrder.TotalAmount,
                createdOrder.PaymentMethod,
                createdOrder.Status,
                createdOrder.CreatedAt,
                createdOrder.Items.Select(i => new OrderItemResponse(
                    i.Id,
                    i.VariantId,
                    i.Variant.VariantName,
                    i.Variant.Product.Name,
                    i.Qty,
                    i.Price,
                    i.Total)).ToList()));
    }

    /// <summary>
    /// Update order status
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateOrderStatus(Guid id, UpdateOrderStatusRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var order = await _context.Orders.FindAsync(id);
        if (order == null)
            return NotFound();

        var validStatuses = new[] { "Pending", "Completed", "Cancelled", "Refunded" };
        if (!validStatuses.Contains(request.Status))
            return BadRequest($"Invalid status. Valid values: {string.Join(", ", validStatuses)}");

        order.Status = request.Status;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Delete an order (only if status is Pending or Cancelled)
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteOrder(Guid id)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var order = await _context.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
            return NotFound();

        if (order.Status == "Completed")
            return BadRequest("Cannot delete completed orders");

        _context.Orders.Remove(order);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
