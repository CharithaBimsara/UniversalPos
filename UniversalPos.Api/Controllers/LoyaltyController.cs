namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LoyaltyController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public LoyaltyController(ApplicationDbContext context)
    {
        _context = context;
    }

    #region Loyalty Program Configuration

    [HttpGet("program")]
    public async Task<ActionResult<LoyaltyProgramDto>> GetLoyaltyProgram()
    {
        var program = await _context.LoyaltyPrograms.FirstOrDefaultAsync(p => p.IsActive);
        if (program == null)
            return NotFound(new { message = "No loyalty program configured" });
        return Ok(program.ToDto());
    }

    [HttpPost("program")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<ActionResult<LoyaltyProgramDto>> CreateOrUpdateProgram(CreateLoyaltyProgramRequest request)
    {
        var existing = await _context.LoyaltyPrograms.FirstOrDefaultAsync();
        
        if (existing != null)
        {
            existing.Name = request.Name;
            existing.Description = request.Description;
            existing.PointsPerCurrencyUnit = request.PointsPerCurrencyUnit;
            existing.RedemptionRate = request.RedemptionRate;
            existing.MinPointsForRedemption = request.MinPointsForRedemption;
            existing.IsActive = true;
        }
        else
        {
            existing = new LoyaltyProgram
            {
                Name = request.Name,
                Description = request.Description,
                PointsPerCurrencyUnit = request.PointsPerCurrencyUnit,
                RedemptionRate = request.RedemptionRate,
                MinPointsForRedemption = request.MinPointsForRedemption,
                IsActive = true
            };
            _context.LoyaltyPrograms.Add(existing);
        }

        await _context.SaveChangesAsync();
        return Ok(existing.ToDto());
    }

    #endregion

    #region Customer Loyalty

    /// <summary>
    /// Get customer loyalty balance and tier
    /// </summary>
    [HttpGet("customer/{customerId:guid}")]
    public async Task<ActionResult<CustomerLoyaltyDto>> GetCustomerLoyalty(Guid customerId)
    {
        var customer = await _context.Customers.FindAsync(customerId);
        if (customer == null) return NotFound();

        var transactions = await _context.LoyaltyTransactions
            .Where(t => t.CustomerId == customerId)
            .OrderByDescending(t => t.CreatedAt)
            .Take(10)
            .ToListAsync();

        return Ok(new CustomerLoyaltyDto(
            customer.Id,
            customer.Name,
            customer.LoyaltyPoints,
            customer.LoyaltyTier,
            customer.TotalSpent,
            transactions.Select(t => t.ToDto()).ToList()
        ));
    }

    /// <summary>
    /// Get customer's loyalty transaction history
    /// </summary>
    [HttpGet("customer/{customerId:guid}/transactions")]
    public async Task<ActionResult<IEnumerable<LoyaltyTransactionDto>>> GetCustomerTransactions(
        Guid customerId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var transactions = await _context.LoyaltyTransactions
            .Where(t => t.CustomerId == customerId)
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(transactions.Select(t => t.ToDto()));
    }

    /// <summary>
    /// Add points to customer (manual adjustment or bonus)
    /// </summary>
    [HttpPost("customer/{customerId:guid}/add")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<CustomerLoyaltyDto>> AddPoints(Guid customerId, AddPointsRequest request)
    {
        var customer = await _context.Customers.FindAsync(customerId);
        if (customer == null) return NotFound();

        var newBalance = customer.LoyaltyPoints + request.Points;
        
        var transaction = new LoyaltyTransaction
        {
            CustomerId = customerId,
            Type = request.IsBonus ? LoyaltyTransactionType.Bonus : LoyaltyTransactionType.Adjusted,
            Points = request.Points,
            BalanceAfter = newBalance,
            Description = request.Reason
        };

        customer.LoyaltyPoints = newBalance;
        UpdateCustomerTier(customer);
        
        _context.LoyaltyTransactions.Add(transaction);
        await _context.SaveChangesAsync();

        return Ok(new CustomerLoyaltyDto(
            customer.Id,
            customer.Name,
            customer.LoyaltyPoints,
            customer.LoyaltyTier,
            customer.TotalSpent,
            new List<LoyaltyTransactionDto> { transaction.ToDto() }
        ));
    }

    /// <summary>
    /// Redeem points for discount
    /// </summary>
    [HttpPost("customer/{customerId:guid}/redeem")]
    public async Task<ActionResult<RedemptionResultDto>> RedeemPoints(Guid customerId, RedeemPointsRequest request)
    {
        var customer = await _context.Customers.FindAsync(customerId);
        if (customer == null) return NotFound();

        var program = await _context.LoyaltyPrograms.FirstOrDefaultAsync(p => p.IsActive);
        if (program == null)
            return BadRequest(new { message = "No loyalty program configured" });

        if (customer.LoyaltyPoints < request.Points)
            return BadRequest(new { message = "Insufficient points" });

        if (program.MinPointsForRedemption.HasValue && request.Points < program.MinPointsForRedemption)
            return BadRequest(new { message = $"Minimum {program.MinPointsForRedemption} points required" });

        // Calculate discount value
        var discountValue = request.Points / program.RedemptionRate;
        var newBalance = customer.LoyaltyPoints - request.Points;

        var transaction = new LoyaltyTransaction
        {
            CustomerId = customerId,
            Type = LoyaltyTransactionType.Redeemed,
            Points = -request.Points,
            BalanceAfter = newBalance,
            Description = $"Redeemed for ${discountValue:F2} discount"
        };

        customer.LoyaltyPoints = newBalance;
        
        _context.LoyaltyTransactions.Add(transaction);
        await _context.SaveChangesAsync();

        return Ok(new RedemptionResultDto(
            request.Points,
            discountValue,
            newBalance
        ));
    }

    /// <summary>
    /// Award points for an order (called after order completion)
    /// </summary>
    [HttpPost("award")]
    public async Task<ActionResult<LoyaltyTransactionDto>> AwardPointsForOrder(AwardPointsRequest request)
    {
        var customer = await _context.Customers.FindAsync(request.CustomerId);
        if (customer == null) return NotFound();

        var program = await _context.LoyaltyPrograms.FirstOrDefaultAsync(p => p.IsActive);
        if (program == null)
            return Ok(new { message = "No loyalty program configured" });

        var pointsEarned = (int)(request.OrderAmount * program.PointsPerCurrencyUnit);
        if (pointsEarned <= 0)
            return Ok(new { message = "No points earned" });

        var newBalance = customer.LoyaltyPoints + pointsEarned;
        
        var transaction = new LoyaltyTransaction
        {
            CustomerId = request.CustomerId,
            OrderId = request.OrderId,
            Type = LoyaltyTransactionType.Earned,
            Points = pointsEarned,
            BalanceAfter = newBalance,
            Description = $"Earned from order"
        };

        customer.LoyaltyPoints = newBalance;
        customer.TotalSpent += request.OrderAmount;
        customer.TotalOrders++;
        customer.LastOrderDate = DateTime.UtcNow;
        UpdateCustomerTier(customer);
        
        _context.LoyaltyTransactions.Add(transaction);
        await _context.SaveChangesAsync();

        return Ok(transaction.ToDto());
    }

    private void UpdateCustomerTier(Customer customer)
    {
        customer.LoyaltyTier = customer.TotalSpent switch
        {
            >= 10000 => "Platinum",
            >= 5000 => "Gold",
            >= 1000 => "Silver",
            _ => "Bronze"
        };
    }

    #endregion
}

// DTOs
public record LoyaltyProgramDto(
    Guid Id,
    string Name,
    string? Description,
    decimal PointsPerCurrencyUnit,
    decimal RedemptionRate,
    int? MinPointsForRedemption,
    bool IsActive
);

public record CustomerLoyaltyDto(
    Guid CustomerId,
    string CustomerName,
    int Points,
    string? Tier,
    decimal TotalSpent,
    List<LoyaltyTransactionDto> RecentTransactions
);

public record LoyaltyTransactionDto(
    Guid Id,
    string Type,
    int Points,
    int BalanceAfter,
    string? Description,
    DateTime CreatedAt
);

public record CreateLoyaltyProgramRequest(
    string Name,
    string? Description,
    decimal PointsPerCurrencyUnit,
    decimal RedemptionRate,
    int? MinPointsForRedemption
);

public record AddPointsRequest(
    int Points,
    string? Reason,
    bool IsBonus = false
);

public record RedeemPointsRequest(
    int Points
);

public record AwardPointsRequest(
    Guid CustomerId,
    Guid? OrderId,
    decimal OrderAmount
);

public record RedemptionResultDto(
    int PointsRedeemed,
    decimal DiscountValue,
    int NewBalance
);

public static class LoyaltyExtensions
{
    public static LoyaltyProgramDto ToDto(this LoyaltyProgram p) => new(
        p.Id, p.Name, p.Description, p.PointsPerCurrencyUnit,
        p.RedemptionRate, p.MinPointsForRedemption, p.IsActive
    );

    public static LoyaltyTransactionDto ToDto(this LoyaltyTransaction t) => new(
        t.Id, t.Type.ToString(), t.Points, t.BalanceAfter, t.Description, t.CreatedAt
    );
}
