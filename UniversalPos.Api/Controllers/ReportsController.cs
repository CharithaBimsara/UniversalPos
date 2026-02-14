namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text;
using UniversalPos.Api.DTOs;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ReportsController(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Get dashboard statistics
    /// </summary>
    [HttpGet("dashboard")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager,Cashier")]
    public async Task<ActionResult<DashboardStatsDto>> GetDashboardStats([FromQuery] Guid? branchId)
    {
        var now = DateTime.UtcNow;
        var today = DateTime.SpecifyKind(now.Date, DateTimeKind.Utc);
        var weekStart = DateTime.SpecifyKind(today.AddDays(-(int)today.DayOfWeek), DateTimeKind.Utc);
        var monthStart = DateTime.SpecifyKind(new DateTime(now.Year, now.Month, 1), DateTimeKind.Utc);
        var yearStart = DateTime.SpecifyKind(new DateTime(now.Year, 1, 1), DateTimeKind.Utc);

        IQueryable<Order> ordersQuery = _context.Orders;
        if (branchId.HasValue)
            ordersQuery = ordersQuery.Where(o => o.BranchId == branchId);

        var completedOrders = ordersQuery.Where(o => o.Status.ToLower() == "completed");

        // Sales calculations
        var todaySales = await completedOrders
            .Where(o => o.CreatedAt >= today)
            .SumAsync(o => o.TotalAmount);

        var weekSales = await completedOrders
            .Where(o => o.CreatedAt >= weekStart)
            .SumAsync(o => o.TotalAmount);

        var monthSales = await completedOrders
            .Where(o => o.CreatedAt >= monthStart)
            .SumAsync(o => o.TotalAmount);

        var yearSales = await completedOrders
            .Where(o => o.CreatedAt >= yearStart)
            .SumAsync(o => o.TotalAmount);

        // Order counts
        var todayOrders = await ordersQuery.CountAsync(o => o.CreatedAt >= today);
        var weekOrders = await ordersQuery.CountAsync(o => o.CreatedAt >= weekStart);
        var monthOrders = await ordersQuery.CountAsync(o => o.CreatedAt >= monthStart);
        var pendingOrders = await ordersQuery.CountAsync(o => o.Status.ToLower() == "pending");

        // Inventory
        var totalProducts = await _context.Products.CountAsync();
        var totalVariants = await _context.ProductVariants.CountAsync();

        IQueryable<Stock> stockQuery = _context.Stocks;
        if (branchId.HasValue)
            stockQuery = stockQuery.Where(s => s.BranchId == branchId);

        var lowStockCount = await stockQuery.CountAsync(s => s.Quantity > 0 && s.Quantity <= 10);
        var outOfStockCount = await stockQuery.CountAsync(s => s.Quantity == 0);

        // Customers
        var totalCustomers = await _context.Customers.CountAsync();
        var newCustomersThisMonth = await _context.Customers
            .CountAsync(c => c.CreatedAt >= monthStart);

        return Ok(new DashboardStatsDto(
            todaySales,
            weekSales,
            monthSales,
            yearSales,
            todayOrders,
            weekOrders,
            monthOrders,
            pendingOrders,
            totalProducts,
            totalVariants,
            lowStockCount,
            outOfStockCount,
            totalCustomers,
            newCustomersThisMonth
        ));
    }

    /// <summary>
    /// Get sales report by date range
    /// </summary>
    [HttpGet("sales")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager,Cashier")]
    public async Task<ActionResult<IEnumerable<SalesReportDto>>> GetSalesReport(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        [FromQuery] Guid? branchId,
        [FromQuery] string groupBy = "day") // day, week, month
    {
        var start = DateTime.SpecifyKind(startDate, DateTimeKind.Utc);
        var end = DateTime.SpecifyKind(endDate.AddDays(1), DateTimeKind.Utc);
        
        var query = _context.Orders
            .Include(o => o.Items)
            .Where(o => o.CreatedAt >= start && o.CreatedAt <= end);

        if (branchId.HasValue)
            query = query.Where(o => o.BranchId == branchId);

        var orders = await query.ToListAsync();

        // Group by date based on parameter
        IEnumerable<IGrouping<string, Order>> grouped = groupBy.ToLower() switch
        {
            "week" => orders.GroupBy(o => $"{o.CreatedAt.Year}-W{GetWeekOfYear(o.CreatedAt):D2}"),
            "month" => orders.GroupBy(o => $"{o.CreatedAt.Year}-{o.CreatedAt.Month:D2}"),
            _ => orders.GroupBy(o => o.CreatedAt.Date.ToString("yyyy-MM-dd"))
        };

        var results = new List<SalesReportDto>();
        
        foreach (var group in grouped.OrderBy(g => g.Key))
        {
            var completed = group.Where(o => o.Status.ToLower() == "completed").ToList();
            var date = group.First().CreatedAt.Date;
            
            if (groupBy.ToLower() == "week")
            {
                // Get first day of that week
                date = GetFirstDayOfWeek(group.First().CreatedAt);
            }
            else if (groupBy.ToLower() == "month")
            {
                date = new DateTime(group.First().CreatedAt.Year, group.First().CreatedAt.Month, 1);
            }

            var totalSales = completed.Sum(o => o.TotalAmount);
            var orderCount = completed.Count;
            var avgOrderValue = orderCount > 0 ? totalSales / orderCount : 0;
            var itemsSold = completed.Sum(o => o.Items.Sum(i => i.Qty));

            results.Add(new SalesReportDto(
                date,
                totalSales,
                orderCount,
                avgOrderValue,
                itemsSold
            ));
        }

        return Ok(results);
    }

    /// <summary>
    /// Get top selling products
    /// </summary>
    [HttpGet("top-products")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager,Cashier")]
    public async Task<ActionResult<IEnumerable<TopProductDto>>> GetTopProducts(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] Guid? branchId,
        [FromQuery] int limit = 10)
    {
        var start = startDate.HasValue 
            ? DateTime.SpecifyKind(startDate.Value, DateTimeKind.Utc) 
            : DateTime.UtcNow.AddDays(-30);
        var end = endDate.HasValue 
            ? DateTime.SpecifyKind(endDate.Value.AddDays(1), DateTimeKind.Utc) 
            : DateTime.UtcNow.AddDays(1);

        var query = _context.Orders
            .Include(o => o.Items)
                .ThenInclude(i => i.Variant)
                    .ThenInclude(v => v.Product)
            .Where(o => o.CreatedAt >= start && o.CreatedAt <= end)
            .Where(o => o.Status.ToLower() == "completed");

        if (branchId.HasValue)
            query = query.Where(o => o.BranchId == branchId);

        var orders = await query.ToListAsync();

        var productSales = orders
            .SelectMany(o => o.Items)
            .GroupBy(i => new { i.VariantId, i.Variant?.ProductId })
            .Select(g => new TopProductDto(
                g.First().Variant?.ProductId ?? Guid.Empty,
                g.First().Variant?.Product?.Name ?? "Unknown",
                g.Key.VariantId,
                g.First().Variant?.VariantName ?? "Unknown",
                g.Sum(i => i.Qty),
                g.Sum(i => i.Total)
            ))
            .OrderByDescending(p => p.Revenue)
            .Take(limit)
            .ToList();

        return Ok(productSales);
    }

    /// <summary>
    /// Get sales by branch
    /// </summary>
    [HttpGet("sales-by-branch")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<ActionResult<IEnumerable<SalesByBranchDto>>> GetSalesByBranch(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate)
    {
        var start = startDate.HasValue 
            ? DateTime.SpecifyKind(startDate.Value, DateTimeKind.Utc) 
            : DateTime.UtcNow.AddDays(-30);
        var end = endDate.HasValue 
            ? DateTime.SpecifyKind(endDate.Value.AddDays(1), DateTimeKind.Utc) 
            : DateTime.UtcNow.AddDays(1);

        // Fetch data first, then group in memory (EF Core can't translate complex GroupBy projections)
        var orders = await _context.Orders
            .Include(o => o.Branch)
            .Where(o => o.CreatedAt >= start && o.CreatedAt <= end)
            .Where(o => o.Status.ToLower() == "completed")
            .ToListAsync();

        var results = orders
            .GroupBy(o => new { o.BranchId, BranchName = o.Branch?.Name ?? "Unknown" })
            .Select(g => new SalesByBranchDto(
                g.Key.BranchId,
                g.Key.BranchName,
                g.Sum(o => o.TotalAmount),
                g.Count()
            ))
            .OrderByDescending(b => b.TotalSales)
            .ToList();

        return Ok(results);
    }

    /// <summary>
    /// Get sales by payment method
    /// </summary>
    [HttpGet("sales-by-payment-method")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager,Cashier")]
    public async Task<ActionResult<IEnumerable<SalesByPaymentMethodDto>>> GetSalesByPaymentMethod(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] Guid? branchId)
    {
        var start = startDate.HasValue 
            ? DateTime.SpecifyKind(startDate.Value, DateTimeKind.Utc) 
            : DateTime.UtcNow.AddDays(-30);
        var end = endDate.HasValue 
            ? DateTime.SpecifyKind(endDate.Value.AddDays(1), DateTimeKind.Utc) 
            : DateTime.UtcNow.AddDays(1);

        var query = _context.Orders
            .Where(o => o.CreatedAt >= start && o.CreatedAt <= end)
            .Where(o => o.Status.ToLower() == "completed");

        if (branchId.HasValue)
            query = query.Where(o => o.BranchId == branchId);

        // Fetch data first, then group in memory (EF Core can't translate complex GroupBy projections)
        var orders = await query.ToListAsync();

        var results = orders
            .GroupBy(o => o.PaymentMethod ?? "Unknown")
            .Select(g => new SalesByPaymentMethodDto(
                g.Key,
                g.Sum(o => o.TotalAmount),
                g.Count()
            ))
            .OrderByDescending(p => p.TotalSales)
            .ToList();

        return Ok(results);
    }

    /// <summary>
    /// Get low stock items
    /// </summary>
    [HttpGet("low-stock")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult> GetLowStock([FromQuery] Guid? branchId, [FromQuery] int threshold = 10)
    {
        var query = _context.Stocks
            .Include(s => s.Branch)
            .Include(s => s.Variant)
                .ThenInclude(v => v.Product)
            .Where(s => s.Quantity <= threshold);

        if (branchId.HasValue)
            query = query.Where(s => s.BranchId == branchId);

        var results = await query
            .OrderBy(s => s.Quantity)
            .Select(s => new
            {
                s.Id,
                BranchId = s.BranchId,
                BranchName = s.Branch.Name,
                ProductId = s.Variant.ProductId,
                ProductName = s.Variant.Product.Name,
                VariantId = s.VariantId,
                VariantName = s.Variant.VariantName,
                Quantity = s.Quantity,
                Status = s.Quantity == 0 ? "Out of Stock" : "Low Stock"
            })
            .ToListAsync();

        return Ok(results);
    }

    /// <summary>
    /// Export sales data as CSV
    /// </summary>
    [HttpGet("export/sales")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> ExportSales(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        [FromQuery] Guid? branchId)
    {
        var start = DateTime.SpecifyKind(startDate, DateTimeKind.Utc);
        var end = DateTime.SpecifyKind(endDate.AddDays(1), DateTimeKind.Utc);
        
        var query = _context.Orders
            .Include(o => o.Branch)
            .Include(o => o.Customer)
            .Include(o => o.Items)
                .ThenInclude(i => i.Variant)
            .Where(o => o.CreatedAt >= start && o.CreatedAt <= end);

        if (branchId.HasValue)
            query = query.Where(o => o.BranchId == branchId);

        var orders = await query.OrderBy(o => o.CreatedAt).ToListAsync();

        var csv = new StringBuilder();
        csv.AppendLine("Order Number,Date,Branch,Customer,Payment Method,Status,Total Amount,Items");

        foreach (var order in orders)
        {
            var items = string.Join("; ", order.Items.Select(i => $"{i.Variant?.VariantName} x{i.Qty}"));
            csv.AppendLine($"\"{order.OrderNumber}\",\"{order.CreatedAt:yyyy-MM-dd HH:mm}\",\"{order.Branch?.Name}\",\"{order.Customer?.Name ?? "Walk-in"}\",\"{order.PaymentMethod}\",\"{order.Status}\",{order.TotalAmount:F2},\"{items}\"");
        }

        var bytes = Encoding.UTF8.GetBytes(csv.ToString());
        return File(bytes, "text/csv", $"sales-report-{startDate:yyyy-MM-dd}-to-{endDate:yyyy-MM-dd}.csv");
    }

    private static int GetWeekOfYear(DateTime date)
    {
        var cal = System.Globalization.CultureInfo.InvariantCulture.Calendar;
        return cal.GetWeekOfYear(date, System.Globalization.CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
    }

    private static DateTime GetFirstDayOfWeek(DateTime date)
    {
        int diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        return date.AddDays(-diff).Date;
    }
}
