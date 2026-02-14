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
public class ExpensesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ExpensesController(ApplicationDbContext context)
    {
        _context = context;
    }

    private Guid? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ExpenseDto>>> GetExpenses(
        [FromQuery] Guid? branchId,
        [FromQuery] ExpenseCategory? category,
        [FromQuery] ExpenseStatus? status,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var query = _context.Expenses
            .Include(e => e.CreatedBy)
            .Include(e => e.ApprovedBy)
            .Include(e => e.Branch)
            .AsQueryable();

        if (branchId.HasValue)
            query = query.Where(e => e.BranchId == branchId.Value);
        if (category.HasValue)
            query = query.Where(e => e.Category == category.Value);
        if (status.HasValue)
            query = query.Where(e => e.Status == status.Value);
        if (fromDate.HasValue)
            query = query.Where(e => e.ExpenseDate >= fromDate.Value);
        if (toDate.HasValue)
            query = query.Where(e => e.ExpenseDate <= toDate.Value);

        var expenses = await query.OrderByDescending(e => e.ExpenseDate).ToListAsync();
        return Ok(expenses.Select(e => e.ToDto()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ExpenseDto>> GetExpense(Guid id)
    {
        var expense = await _context.Expenses
            .Include(e => e.CreatedBy)
            .Include(e => e.ApprovedBy)
            .Include(e => e.Branch)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (expense == null) return NotFound();
        return Ok(expense.ToDto());
    }

    [HttpGet("summary")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<ExpenseSummaryDto>> GetExpenseSummary(
        [FromQuery] Guid? branchId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var query = _context.Expenses.Where(e => e.Status == ExpenseStatus.Approved || e.Status == ExpenseStatus.Paid);

        if (branchId.HasValue)
            query = query.Where(e => e.BranchId == branchId.Value);
        if (fromDate.HasValue)
            query = query.Where(e => e.ExpenseDate >= fromDate.Value);
        if (toDate.HasValue)
            query = query.Where(e => e.ExpenseDate <= toDate.Value);

        var expenses = await query.ToListAsync();
        
        var byCategory = expenses
            .GroupBy(e => e.Category)
            .ToDictionary(g => g.Key.ToString(), g => g.Sum(e => e.Amount));

        return Ok(new ExpenseSummaryDto(
            expenses.Sum(e => e.Amount),
            expenses.Count,
            byCategory
        ));
    }

    [HttpPost]
    public async Task<ActionResult<ExpenseDto>> CreateExpense(CreateExpenseRequest request)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var expense = new Expense
        {
            Title = request.Title,
            Description = request.Description,
            Category = Enum.Parse<ExpenseCategory>(request.Category, true),
            Amount = request.Amount,
            ExpenseDate = request.ExpenseDate ?? DateTime.UtcNow,
            ReceiptNumber = request.ReceiptNumber,
            PaymentMethod = Enum.Parse<PaymentMethodType>(request.PaymentMethod ?? "Cash", true),
            PaymentReference = request.PaymentReference,
            Status = ExpenseStatus.Pending,
            BranchId = request.BranchId,
            CreatedByUserId = userId.Value
        };

        _context.Expenses.Add(expense);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetExpense), new { id = expense.Id }, expense.ToDto());
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<ExpenseDto>> ApproveExpense(Guid id, ApproveExpenseRequest request)
    {
        var userId = GetCurrentUserId();
        
        var expense = await _context.Expenses.FindAsync(id);
        if (expense == null) return NotFound();
        if (expense.Status != ExpenseStatus.Pending)
            return BadRequest(new { message = "Expense is not pending approval" });

        expense.Status = ExpenseStatus.Approved;
        expense.ApprovedByUserId = userId;
        expense.ApprovalNotes = request.Notes;

        await _context.SaveChangesAsync();
        return Ok(expense.ToDto());
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<ExpenseDto>> RejectExpense(Guid id, RejectExpenseRequest request)
    {
        var userId = GetCurrentUserId();
        
        var expense = await _context.Expenses.FindAsync(id);
        if (expense == null) return NotFound();
        if (expense.Status != ExpenseStatus.Pending)
            return BadRequest(new { message = "Expense is not pending approval" });

        expense.Status = ExpenseStatus.Rejected;
        expense.ApprovedByUserId = userId;
        expense.ApprovalNotes = request.Reason;

        await _context.SaveChangesAsync();
        return Ok(expense.ToDto());
    }

    [HttpPost("{id:guid}/pay")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<ExpenseDto>> MarkAsPaid(Guid id)
    {
        var expense = await _context.Expenses.FindAsync(id);
        if (expense == null) return NotFound();
        if (expense.Status != ExpenseStatus.Approved)
            return BadRequest(new { message = "Expense must be approved first" });

        expense.Status = ExpenseStatus.Paid;

        await _context.SaveChangesAsync();
        return Ok(expense.ToDto());
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> DeleteExpense(Guid id)
    {
        var expense = await _context.Expenses.FindAsync(id);
        if (expense == null) return NotFound();

        if (expense.Status == ExpenseStatus.Paid)
            return BadRequest(new { message = "Cannot delete paid expense" });

        _context.Expenses.Remove(expense);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}

// DTOs
public record ExpenseDto(
    Guid Id,
    string Title,
    string? Description,
    string Category,
    decimal Amount,
    DateTime ExpenseDate,
    string? ReceiptNumber,
    string PaymentMethod,
    string? PaymentReference,
    string Status,
    string? ApprovalNotes,
    string? CreatedByName,
    string? ApprovedByName,
    string? BranchName,
    DateTime CreatedAt
);

public record ExpenseSummaryDto(
    decimal TotalAmount,
    int TotalCount,
    Dictionary<string, decimal> ByCategory
);

public record CreateExpenseRequest(
    string Title,
    string? Description,
    string Category, // Rent, Utilities, Salaries, etc.
    decimal Amount,
    DateTime? ExpenseDate,
    string? ReceiptNumber,
    string? PaymentMethod,
    string? PaymentReference,
    Guid BranchId
);

public record ApproveExpenseRequest(
    string? Notes
);

public record RejectExpenseRequest(
    string Reason
);

public static class ExpenseExtensions
{
    public static ExpenseDto ToDto(this Expense e) => new(
        e.Id,
        e.Title,
        e.Description,
        e.Category.ToString(),
        e.Amount,
        e.ExpenseDate,
        e.ReceiptNumber,
        e.PaymentMethod.ToString(),
        e.PaymentReference,
        e.Status.ToString(),
        e.ApprovalNotes,
        e.CreatedBy?.Name,
        e.ApprovedBy?.Name,
        e.Branch?.Name,
        e.CreatedAt
    );
}
