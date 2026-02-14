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
public class ShiftsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ShiftsController(ApplicationDbContext context)
    {
        _context = context;
    }

    private Guid? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
    }

    /// <summary>
    /// Get all shifts with optional filters
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<IEnumerable<ShiftDto>>> GetShifts(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? userId,
        [FromQuery] ShiftStatus? status,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var query = _context.Shifts
            .Include(s => s.User)
            .Include(s => s.Branch)
            .AsQueryable();

        if (branchId.HasValue)
            query = query.Where(s => s.BranchId == branchId.Value);
        if (userId.HasValue)
            query = query.Where(s => s.UserId == userId.Value);
        if (status.HasValue)
            query = query.Where(s => s.Status == status.Value);
        if (fromDate.HasValue)
            query = query.Where(s => s.StartTime >= fromDate.Value);
        if (toDate.HasValue)
            query = query.Where(s => s.StartTime <= toDate.Value);

        var shifts = await query.OrderByDescending(s => s.StartTime).ToListAsync();
        return Ok(shifts.Select(s => s.ToDto()));
    }

    /// <summary>
    /// Get current open shift for logged-in user
    /// </summary>
    [HttpGet("current")]
    public async Task<ActionResult<ShiftDto>> GetCurrentShift()
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var shift = await _context.Shifts
            .Include(s => s.User)
            .Include(s => s.Branch)
            .FirstOrDefaultAsync(s => s.UserId == userId.Value && s.Status == ShiftStatus.Open);

        if (shift == null)
            return NotFound(new { message = "No open shift found" });

        return Ok(shift.ToDto());
    }

    /// <summary>
    /// Get shift by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ShiftDto>> GetShift(Guid id)
    {
        var shift = await _context.Shifts
            .Include(s => s.User)
            .Include(s => s.Branch)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shift == null) return NotFound();
        return Ok(shift.ToDto());
    }

    /// <summary>
    /// Open a new shift
    /// </summary>
    [HttpPost("open")]
    public async Task<ActionResult<ShiftDto>> OpenShift(OpenShiftRequest request)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        // Check if user already has an open shift
        var existingShift = await _context.Shifts
            .FirstOrDefaultAsync(s => s.UserId == userId.Value && s.Status == ShiftStatus.Open);

        if (existingShift != null)
            return BadRequest(new { message = "You already have an open shift. Please close it first." });

        // Generate shift number
        var today = DateTime.UtcNow.Date;
        var shiftCount = await _context.Shifts
            .CountAsync(s => s.BranchId == request.BranchId && s.CreatedAt >= today);
        var shiftNumber = $"SH{today:yyyyMMdd}-{(shiftCount + 1):D3}";

        var shift = new Shift
        {
            ShiftNumber = shiftNumber,
            StartTime = DateTime.UtcNow,
            OpeningCash = request.OpeningCash,
            OpeningNotes = request.Notes,
            Status = ShiftStatus.Open,
            BranchId = request.BranchId,
            UserId = userId.Value
        };

        _context.Shifts.Add(shift);
        await _context.SaveChangesAsync();

        // Reload with includes
        shift = await _context.Shifts
            .Include(s => s.User)
            .Include(s => s.Branch)
            .FirstAsync(s => s.Id == shift.Id);

        return CreatedAtAction(nameof(GetShift), new { id = shift.Id }, shift.ToDto());
    }

    /// <summary>
    /// Close a shift
    /// </summary>
    [HttpPost("{id:guid}/close")]
    public async Task<ActionResult<ShiftDto>> CloseShift(Guid id, CloseShiftRequest request)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var shift = await _context.Shifts
            .Include(s => s.User)
            .Include(s => s.Branch)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shift == null) return NotFound();

        // Only the shift owner or admin can close the shift
        var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
        if (shift.UserId != userId.Value && userRole != "SuperAdmin" && userRole != "Admin")
            return Forbid();

        if (shift.Status != ShiftStatus.Open)
            return BadRequest(new { message = "Shift is not open" });

        // Calculate expected cash = opening + cash sales - cash paid out + cash received
        var expectedCash = shift.OpeningCash + shift.CashSales - shift.CashPaidOut + shift.CashReceived - shift.TotalRefunds;

        shift.EndTime = DateTime.UtcNow;
        shift.ClosingCash = request.ClosingCash;
        shift.ExpectedCash = expectedCash;
        shift.CashDifference = request.ClosingCash - expectedCash;
        shift.ClosingNotes = request.Notes;
        shift.Status = ShiftStatus.Closed;

        await _context.SaveChangesAsync();
        return Ok(shift.ToDto());
    }

    /// <summary>
    /// Add cash payout to shift (e.g., petty cash expense)
    /// </summary>
    [HttpPost("{id:guid}/payout")]
    public async Task<ActionResult<ShiftDto>> AddPayout(Guid id, CashMovementRequest request)
    {
        var shift = await _context.Shifts.FindAsync(id);
        if (shift == null) return NotFound();
        if (shift.Status != ShiftStatus.Open)
            return BadRequest(new { message = "Shift is not open" });

        shift.CashPaidOut += request.Amount;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Payout recorded", newTotal = shift.CashPaidOut });
    }

    /// <summary>
    /// Add cash received to shift (e.g., cash drop)
    /// </summary>
    [HttpPost("{id:guid}/cashin")]
    public async Task<ActionResult<ShiftDto>> AddCashIn(Guid id, CashMovementRequest request)
    {
        var shift = await _context.Shifts.FindAsync(id);
        if (shift == null) return NotFound();
        if (shift.Status != ShiftStatus.Open)
            return BadRequest(new { message = "Shift is not open" });

        shift.CashReceived += request.Amount;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Cash in recorded", newTotal = shift.CashReceived });
    }

    /// <summary>
    /// Get shift summary report
    /// </summary>
    [HttpGet("{id:guid}/summary")]
    public async Task<ActionResult<ShiftSummaryDto>> GetShiftSummary(Guid id)
    {
        var shift = await _context.Shifts
            .Include(s => s.User)
            .Include(s => s.Branch)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shift == null) return NotFound();

        return Ok(new ShiftSummaryDto(
            shift.ToDto(),
            shift.OpeningCash,
            shift.CashSales,
            shift.CardSales,
            shift.OtherSales,
            shift.TotalSales,
            shift.TotalRefunds,
            shift.CashPaidOut,
            shift.CashReceived,
            shift.ExpectedCash ?? (shift.OpeningCash + shift.CashSales - shift.CashPaidOut + shift.CashReceived - shift.TotalRefunds),
            shift.ClosingCash ?? 0,
            shift.CashDifference ?? 0,
            shift.TotalTransactions
        ));
    }
}

// DTOs
public record ShiftDto(
    Guid Id,
    string ShiftNumber,
    DateTime StartTime,
    DateTime? EndTime,
    string Status,
    decimal OpeningCash,
    decimal TotalSales,
    int TotalTransactions,
    string? UserName,
    string? BranchName,
    Guid UserId,
    Guid BranchId,
    DateTime CreatedAt
);

public record OpenShiftRequest(
    Guid BranchId,
    decimal OpeningCash,
    string? Notes
);

public record CloseShiftRequest(
    decimal ClosingCash,
    string? Notes
);

public record CashMovementRequest(
    decimal Amount,
    string? Reason
);

public record ShiftSummaryDto(
    ShiftDto Shift,
    decimal OpeningCash,
    decimal CashSales,
    decimal CardSales,
    decimal OtherSales,
    decimal TotalSales,
    decimal TotalRefunds,
    decimal CashPaidOut,
    decimal CashReceived,
    decimal ExpectedCash,
    decimal ClosingCash,
    decimal CashDifference,
    int TotalTransactions
);

public static class ShiftExtensions
{
    public static ShiftDto ToDto(this Shift s) => new(
        s.Id,
        s.ShiftNumber,
        s.StartTime,
        s.EndTime,
        s.Status.ToString(),
        s.OpeningCash,
        s.TotalSales,
        s.TotalTransactions,
        s.User?.Name,
        s.Branch?.Name,
        s.UserId,
        s.BranchId,
        s.CreatedAt
    );
}
