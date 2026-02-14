namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversalPos.Api.DTOs;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
public class SubscriptionPlansController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public SubscriptionPlansController(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Get all subscription plans (public - for pricing page)
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<SubscriptionPlanDto>>> GetPlans([FromQuery] bool? activeOnly = true)
    {
        var query = _context.SubscriptionPlans.AsQueryable();
        
        if (activeOnly == true)
            query = query.Where(p => p.IsActive);
            
        var plans = await query
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.MonthlyPrice)
            .ToListAsync();

        return Ok(plans.Select(p => p.ToDto()));
    }

    /// <summary>
    /// Get a specific subscription plan by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SubscriptionPlanDto>> GetPlan(Guid id)
    {
        var plan = await _context.SubscriptionPlans.FindAsync(id);

        if (plan == null)
            return NotFound();

        return Ok(plan.ToDto());
    }

    /// <summary>
    /// Create a new subscription plan (SuperAdmin only)
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<SubscriptionPlanDto>> CreatePlan(CreateSubscriptionPlanRequest request)
    {
        var plan = new SubscriptionPlan
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            MonthlyPrice = request.MonthlyPrice,
            YearlyPrice = request.YearlyPrice,
            Currency = request.Currency,
            MaxUsers = request.MaxUsers,
            MaxBranches = request.MaxBranches,
            MaxProducts = request.MaxProducts,
            MaxOrdersPerMonth = request.MaxOrdersPerMonth,
            TrialDays = request.TrialDays,
            IsActive = request.IsActive,
            SortOrder = request.SortOrder,
            HasReports = request.HasReports,
            HasAdvancedInventory = request.HasAdvancedInventory,
            HasMultipleBranches = request.HasMultipleBranches,
            HasCustomerManagement = request.HasCustomerManagement,
            HasSupplierManagement = request.HasSupplierManagement,
            HasPurchaseOrders = request.HasPurchaseOrders,
            HasExpenseTracking = request.HasExpenseTracking,
            HasApiAccess = request.HasApiAccess,
            HasBarcodeScanner = request.HasBarcodeScanner,
            HasReceiptPrinting = request.HasReceiptPrinting,
            HasEmailSupport = request.HasEmailSupport,
            HasPhoneSupport = request.HasPhoneSupport,
            HasPrioritySupport = request.HasPrioritySupport,
            FeaturesJson = request.FeaturesJson,
            CreatedAt = DateTime.UtcNow
        };

        _context.SubscriptionPlans.Add(plan);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetPlan), new { id = plan.Id }, plan.ToDto());
    }

    /// <summary>
    /// Update an existing subscription plan (SuperAdmin only)
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<SubscriptionPlanDto>> UpdatePlan(Guid id, UpdateSubscriptionPlanRequest request)
    {
        var plan = await _context.SubscriptionPlans.FindAsync(id);
        if (plan == null)
            return NotFound();

        plan.Name = request.Name;
        plan.Description = request.Description;
        plan.MonthlyPrice = request.MonthlyPrice;
        plan.YearlyPrice = request.YearlyPrice;
        plan.Currency = request.Currency;
        plan.MaxUsers = request.MaxUsers;
        plan.MaxBranches = request.MaxBranches;
        plan.MaxProducts = request.MaxProducts;
        plan.MaxOrdersPerMonth = request.MaxOrdersPerMonth;
        plan.TrialDays = request.TrialDays;
        plan.IsActive = request.IsActive;
        plan.SortOrder = request.SortOrder;
        plan.HasReports = request.HasReports;
        plan.HasAdvancedInventory = request.HasAdvancedInventory;
        plan.HasMultipleBranches = request.HasMultipleBranches;
        plan.HasCustomerManagement = request.HasCustomerManagement;
        plan.HasSupplierManagement = request.HasSupplierManagement;
        plan.HasPurchaseOrders = request.HasPurchaseOrders;
        plan.HasExpenseTracking = request.HasExpenseTracking;
        plan.HasApiAccess = request.HasApiAccess;
        plan.HasBarcodeScanner = request.HasBarcodeScanner;
        plan.HasReceiptPrinting = request.HasReceiptPrinting;
        plan.HasEmailSupport = request.HasEmailSupport;
        plan.HasPhoneSupport = request.HasPhoneSupport;
        plan.HasPrioritySupport = request.HasPrioritySupport;
        plan.FeaturesJson = request.FeaturesJson;

        await _context.SaveChangesAsync();

        return Ok(plan.ToDto());
    }

    /// <summary>
    /// Delete a subscription plan (SuperAdmin only)
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> DeletePlan(Guid id)
    {
        var plan = await _context.SubscriptionPlans.FindAsync(id);
        if (plan == null)
            return NotFound();

        // Check if any tenants are using this plan
        var tenantsUsingPlan = await _context.Tenants.AnyAsync(t => t.PlanId == id);
        if (tenantsUsingPlan)
            return BadRequest(new { message = "Cannot delete plan that is in use by tenants" });

        _context.SubscriptionPlans.Remove(plan);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
