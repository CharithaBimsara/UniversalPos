namespace UniversalPos.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using UniversalPos.Application.Interfaces;
using UniversalPos.Domain.Entities;

public class ApplicationDbContext : DbContext
{
    private readonly ICurrentTenantService _currentTenantService;
    private Guid? CurrentTenantId => _currentTenantService.TenantId;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ICurrentTenantService currentTenantService)
        : base(options)
    {
        _currentTenantService = currentTenantService;
    }

    // SaaS Core
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Branch> Branches => Set<Branch>();
    
    // Users & Auth
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    // Inventory
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<Stock> Stocks => Set<Stock>();

    // Sales & People
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    
    // Suppliers & Purchasing
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    
    // Pricing & Tax
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<Discount> Discounts => Set<Discount>();
    public DbSet<TaxRate> TaxRates => Set<TaxRate>();
    
    // Operations
    public DbSet<Shift> Shifts => Set<Shift>();
    public DbSet<Return> Returns => Set<Return>();
    public DbSet<ReturnItem> ReturnItems => Set<ReturnItem>();
    public DbSet<Expense> Expenses => Set<Expense>();
    
    // Loyalty
    public DbSet<LoyaltyProgram> LoyaltyPrograms => Set<LoyaltyProgram>();
    public DbSet<LoyaltyTransaction> LoyaltyTransactions => Set<LoyaltyTransaction>();
    
    // Audit
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Configure entity relationships
        ConfigureRelationships(builder);

        // Apply Global Query Filters for Multi-Tenancy
        ApplyGlobalQueryFilters(builder);

        // Configure indexes
        ConfigureIndexes(builder);
    }

    private void ConfigureRelationships(ModelBuilder builder)
    {
        // Tenant -> SubscriptionPlan
        builder.Entity<Tenant>()
            .HasOne(t => t.Plan)
            .WithMany()
            .HasForeignKey(t => t.PlanId)
            .OnDelete(DeleteBehavior.Restrict);

        // Branch -> Tenant
        builder.Entity<Branch>()
            .HasOne(b => b.Tenant)
            .WithMany(t => t.Branches)
            .HasForeignKey(b => b.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
            
        // User -> Tenant
        builder.Entity<User>()
            .HasOne(u => u.Tenant)
            .WithMany(t => t.Users)
            .HasForeignKey(u => u.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
            
        // User -> Branch
        builder.Entity<User>()
            .HasOne(u => u.Branch)
            .WithMany()
            .HasForeignKey(u => u.BranchId)
            .OnDelete(DeleteBehavior.SetNull);
            
        // RefreshToken -> User
        builder.Entity<RefreshToken>()
            .HasOne(r => r.User)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Product -> Category
        builder.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // ProductVariant -> Product
        builder.Entity<ProductVariant>()
            .HasOne(pv => pv.Product)
            .WithMany(p => p.Variants)
            .HasForeignKey(pv => pv.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        // Stock -> Branch & ProductVariant
        builder.Entity<Stock>()
            .HasOne(s => s.Branch)
            .WithMany(b => b.Stocks)
            .HasForeignKey(s => s.BranchId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Stock>()
            .HasOne(s => s.Variant)
            .WithMany(pv => pv.Stocks)
            .HasForeignKey(s => s.VariantId)
            .OnDelete(DeleteBehavior.Cascade);

        // Order -> Branch & Customer
        builder.Entity<Order>()
            .HasOne(o => o.Branch)
            .WithMany(b => b.Orders)
            .HasForeignKey(o => o.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Order>()
            .HasOne(o => o.Customer)
            .WithMany(c => c.Orders)
            .HasForeignKey(o => o.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);

        // OrderItem -> Order & ProductVariant
        builder.Entity<OrderItem>()
            .HasOne(oi => oi.Order)
            .WithMany(o => o.Items)
            .HasForeignKey(oi => oi.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<OrderItem>()
            .HasOne(oi => oi.Variant)
            .WithMany(pv => pv.OrderItems)
            .HasForeignKey(oi => oi.VariantId)
            .OnDelete(DeleteBehavior.Restrict);

        // Configure decimal precision
        builder.Entity<ProductVariant>()
            .Property(pv => pv.CostPrice)
            .HasPrecision(18, 2);

        builder.Entity<ProductVariant>()
            .Property(pv => pv.SellingPrice)
            .HasPrecision(18, 2);

        builder.Entity<Order>()
            .Property(o => o.TotalAmount)
            .HasPrecision(18, 2);

        builder.Entity<OrderItem>()
            .Property(oi => oi.Price)
            .HasPrecision(18, 2);

        builder.Entity<OrderItem>()
            .Property(oi => oi.Total)
            .HasPrecision(18, 2);
            
        // Subscription Plan pricing precision
        builder.Entity<SubscriptionPlan>()
            .Property(sp => sp.MonthlyPrice)
            .HasPrecision(18, 2);
            
        builder.Entity<SubscriptionPlan>()
            .Property(sp => sp.YearlyPrice)
            .HasPrecision(18, 2);
            
        // ==== NEW ENTITY CONFIGURATIONS ====
        
        // Supplier -> Tenant
        builder.Entity<Supplier>()
            .HasOne(s => s.Tenant)
            .WithMany()
            .HasForeignKey(s => s.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.Entity<Supplier>()
            .Property(s => s.Balance)
            .HasPrecision(18, 2);
            
        // PurchaseOrder relationships
        builder.Entity<PurchaseOrder>()
            .HasOne(po => po.Tenant)
            .WithMany()
            .HasForeignKey(po => po.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.Entity<PurchaseOrder>()
            .HasOne(po => po.Supplier)
            .WithMany(s => s.PurchaseOrders)
            .HasForeignKey(po => po.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);
            
        builder.Entity<PurchaseOrder>()
            .HasOne(po => po.Branch)
            .WithMany()
            .HasForeignKey(po => po.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
            
        builder.Entity<PurchaseOrder>()
            .Property(po => po.SubTotal)
            .HasPrecision(18, 2);
            
        builder.Entity<PurchaseOrder>()
            .Property(po => po.TaxAmount)
            .HasPrecision(18, 2);
            
        builder.Entity<PurchaseOrder>()
            .Property(po => po.ShippingCost)
            .HasPrecision(18, 2);
            
        builder.Entity<PurchaseOrder>()
            .Property(po => po.TotalAmount)
            .HasPrecision(18, 2);
            
        // PurchaseOrderItem relationships
        builder.Entity<PurchaseOrderItem>()
            .HasOne(poi => poi.PurchaseOrder)
            .WithMany(po => po.Items)
            .HasForeignKey(poi => poi.PurchaseOrderId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.Entity<PurchaseOrderItem>()
            .HasOne(poi => poi.Product)
            .WithMany()
            .HasForeignKey(poi => poi.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
            
        builder.Entity<PurchaseOrderItem>()
            .Property(poi => poi.UnitCost)
            .HasPrecision(18, 2);
            
        builder.Entity<PurchaseOrderItem>()
            .Property(poi => poi.TotalCost)
            .HasPrecision(18, 2);
            
        // PaymentMethod -> Tenant
        builder.Entity<PaymentMethod>()
            .HasOne(pm => pm.Tenant)
            .WithMany()
            .HasForeignKey(pm => pm.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.Entity<PaymentMethod>()
            .Property(pm => pm.ProcessingFeePercent)
            .HasPrecision(5, 2);
        builder.Entity<PaymentMethod>()
            .Property(pm => pm.ProcessingFeeFixed)
            .HasPrecision(18, 2);
            
        // Discount -> Tenant
        builder.Entity<Discount>()
            .HasOne(d => d.Tenant)
            .WithMany()
            .HasForeignKey(d => d.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.Entity<Discount>()
            .Property(d => d.Value)
            .HasPrecision(18, 2);
        builder.Entity<Discount>()
            .Property(d => d.MinOrderAmount)
            .HasPrecision(18, 2);
        builder.Entity<Discount>()
            .Property(d => d.MaxDiscountAmount)
            .HasPrecision(18, 2);
            
        // TaxRate -> Tenant
        builder.Entity<TaxRate>()
            .HasOne(tr => tr.Tenant)
            .WithMany()
            .HasForeignKey(tr => tr.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.Entity<TaxRate>()
            .Property(tr => tr.Rate)
            .HasPrecision(5, 2);
            
        // Shift relationships
        builder.Entity<Shift>()
            .HasOne(s => s.Tenant)
            .WithMany()
            .HasForeignKey(s => s.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.Entity<Shift>()
            .HasOne(s => s.Branch)
            .WithMany()
            .HasForeignKey(s => s.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
            
        builder.Entity<Shift>()
            .HasOne(s => s.User)
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);
            
        builder.Entity<Shift>()
            .Property(s => s.OpeningCash).HasPrecision(18, 2);
        builder.Entity<Shift>()
            .Property(s => s.ClosingCash).HasPrecision(18, 2);
        builder.Entity<Shift>()
            .Property(s => s.ExpectedCash).HasPrecision(18, 2);
        builder.Entity<Shift>()
            .Property(s => s.CashDifference).HasPrecision(18, 2);
        builder.Entity<Shift>()
            .Property(s => s.TotalSales).HasPrecision(18, 2);
        builder.Entity<Shift>()
            .Property(s => s.TotalRefunds).HasPrecision(18, 2);
        builder.Entity<Shift>()
            .Property(s => s.CashSales).HasPrecision(18, 2);
        builder.Entity<Shift>()
            .Property(s => s.CardSales).HasPrecision(18, 2);
        builder.Entity<Shift>()
            .Property(s => s.OtherSales).HasPrecision(18, 2);
        builder.Entity<Shift>()
            .Property(s => s.CashPaidOut).HasPrecision(18, 2);
        builder.Entity<Shift>()
            .Property(s => s.CashReceived).HasPrecision(18, 2);
            
        // Return relationships
        builder.Entity<Return>()
            .HasOne(r => r.Tenant)
            .WithMany()
            .HasForeignKey(r => r.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.Entity<Return>()
            .HasOne(r => r.Order)
            .WithMany()
            .HasForeignKey(r => r.OrderId)
            .OnDelete(DeleteBehavior.Restrict);
            
        builder.Entity<Return>()
            .Property(r => r.TotalAmount).HasPrecision(18, 2);
        builder.Entity<Return>()
            .Property(r => r.RefundedAmount).HasPrecision(18, 2);
            
        // ReturnItem relationships
        builder.Entity<ReturnItem>()
            .HasOne(ri => ri.Return)
            .WithMany(r => r.Items)
            .HasForeignKey(ri => ri.ReturnId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.Entity<ReturnItem>()
            .Property(ri => ri.UnitPrice).HasPrecision(18, 2);
        builder.Entity<ReturnItem>()
            .Property(ri => ri.TotalAmount).HasPrecision(18, 2);
            
        // Expense relationships
        builder.Entity<Expense>()
            .HasOne(e => e.Tenant)
            .WithMany()
            .HasForeignKey(e => e.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.Entity<Expense>()
            .Property(e => e.Amount).HasPrecision(18, 2);
            
        // LoyaltyProgram -> Tenant
        builder.Entity<LoyaltyProgram>()
            .HasOne(lp => lp.Tenant)
            .WithMany()
            .HasForeignKey(lp => lp.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.Entity<LoyaltyProgram>()
            .Property(lp => lp.PointsPerCurrencyUnit).HasPrecision(18, 4);
        builder.Entity<LoyaltyProgram>()
            .Property(lp => lp.RedemptionRate).HasPrecision(18, 4);
            
        // LoyaltyTransaction relationships
        builder.Entity<LoyaltyTransaction>()
            .HasOne(lt => lt.Customer)
            .WithMany(c => c.LoyaltyTransactions)
            .HasForeignKey(lt => lt.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.Entity<LoyaltyTransaction>()
            .HasOne(lt => lt.Tenant)
            .WithMany()
            .HasForeignKey(lt => lt.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
            
        // Payment relationships
        builder.Entity<Payment>()
            .HasOne(p => p.Order)
            .WithMany()
            .HasForeignKey(p => p.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.Entity<Payment>()
            .HasOne(p => p.Tenant)
            .WithMany()
            .HasForeignKey(p => p.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.Entity<Payment>()
            .Property(p => p.Amount).HasPrecision(18, 2);
            
        // AuditLog relationships (optional tenant)
        builder.Entity<AuditLog>()
            .HasOne(al => al.Tenant)
            .WithMany()
            .HasForeignKey(al => al.TenantId)
            .OnDelete(DeleteBehavior.SetNull);
            
        builder.Entity<AuditLog>()
            .HasOne(al => al.User)
            .WithMany()
            .HasForeignKey(al => al.UserId)
            .OnDelete(DeleteBehavior.SetNull);
            
        // Customer precision
        builder.Entity<Customer>()
            .Property(c => c.StoreCredit).HasPrecision(18, 2);
        builder.Entity<Customer>()
            .Property(c => c.CreditLimit).HasPrecision(18, 2);
        builder.Entity<Customer>()
            .Property(c => c.OutstandingBalance).HasPrecision(18, 2);
        builder.Entity<Customer>()
            .Property(c => c.TotalSpent).HasPrecision(18, 2);
    }

    private void ApplyGlobalQueryFilters(ModelBuilder builder)
    {
        // Apply tenant filter to all tenant-specific entities
        // SubscriptionPlan is NOT filtered (shared across all tenants)
        // Tenant is NOT filtered (needed for tenant lookup)

        builder.Entity<Branch>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);

        builder.Entity<Category>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);

        builder.Entity<Product>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);

        builder.Entity<ProductVariant>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);

        builder.Entity<Stock>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);

        builder.Entity<Customer>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);

        builder.Entity<Order>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);

        builder.Entity<OrderItem>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);
            
        // User filter (SuperAdmins have null TenantId)
        builder.Entity<User>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == null || e.TenantId == CurrentTenantId);
            
        // New entity filters
        builder.Entity<Supplier>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);
            
        builder.Entity<PurchaseOrder>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);
            
        builder.Entity<PurchaseOrderItem>()
            .HasQueryFilter(e => CurrentTenantId == null || e.PurchaseOrder!.TenantId == CurrentTenantId);
            
        builder.Entity<PaymentMethod>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);
            
        builder.Entity<Discount>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);
            
        builder.Entity<TaxRate>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);
            
        builder.Entity<Shift>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);
            
        builder.Entity<Return>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);
            
        builder.Entity<ReturnItem>()
            .HasQueryFilter(e => CurrentTenantId == null || e.Return!.TenantId == CurrentTenantId);
            
        builder.Entity<Expense>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);
            
        builder.Entity<LoyaltyProgram>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);
            
        builder.Entity<LoyaltyTransaction>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);
            
        builder.Entity<Payment>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == CurrentTenantId);
            
        // AuditLog - no tenant filter (can be viewed by SuperAdmin across all)
        builder.Entity<AuditLog>()
            .HasQueryFilter(e => CurrentTenantId == null || e.TenantId == null || e.TenantId == CurrentTenantId);
    }

    private void ConfigureIndexes(ModelBuilder builder)
    {
        // Tenant indexes
        builder.Entity<Branch>()
            .HasIndex(e => e.TenantId);

        builder.Entity<Category>()
            .HasIndex(e => e.TenantId);

        builder.Entity<Product>()
            .HasIndex(e => e.TenantId);

        builder.Entity<Product>()
            .HasIndex(e => new { e.TenantId, e.CategoryId });

        builder.Entity<ProductVariant>()
            .HasIndex(e => e.TenantId);

        builder.Entity<ProductVariant>()
            .HasIndex(e => e.Barcode);

        builder.Entity<ProductVariant>()
            .HasIndex(e => e.SKU);

        builder.Entity<Stock>()
            .HasIndex(e => new { e.BranchId, e.VariantId })
            .IsUnique();

        builder.Entity<Customer>()
            .HasIndex(e => e.TenantId);

        builder.Entity<Customer>()
            .HasIndex(e => new { e.TenantId, e.Mobile });

        builder.Entity<Order>()
            .HasIndex(e => e.TenantId);

        builder.Entity<Order>()
            .HasIndex(e => new { e.TenantId, e.OrderNumber })
            .IsUnique();

        builder.Entity<OrderItem>()
            .HasIndex(e => e.TenantId);
            
        // User indexes
        builder.Entity<User>()
            .HasIndex(e => e.Email)
            .IsUnique();
            
        builder.Entity<User>()
            .HasIndex(e => e.TenantId);
            
        builder.Entity<RefreshToken>()
            .HasIndex(e => e.Token);
            
        // New entity indexes
        builder.Entity<Supplier>()
            .HasIndex(e => e.TenantId);
            
        builder.Entity<PurchaseOrder>()
            .HasIndex(e => e.TenantId);
        builder.Entity<PurchaseOrder>()
            .HasIndex(e => new { e.TenantId, e.OrderNumber })
            .IsUnique();
            
        builder.Entity<PaymentMethod>()
            .HasIndex(e => e.TenantId);
            
        builder.Entity<Discount>()
            .HasIndex(e => e.TenantId);
        builder.Entity<Discount>()
            .HasIndex(e => new { e.TenantId, e.Code })
            .IsUnique();
            
        builder.Entity<TaxRate>()
            .HasIndex(e => e.TenantId);
        builder.Entity<TaxRate>()
            .HasIndex(e => new { e.TenantId, e.Code })
            .IsUnique();
            
        builder.Entity<Shift>()
            .HasIndex(e => e.TenantId);
        builder.Entity<Shift>()
            .HasIndex(e => new { e.TenantId, e.ShiftNumber })
            .IsUnique();
        builder.Entity<Shift>()
            .HasIndex(e => new { e.UserId, e.Status });
            
        builder.Entity<Return>()
            .HasIndex(e => e.TenantId);
        builder.Entity<Return>()
            .HasIndex(e => new { e.TenantId, e.ReturnNumber })
            .IsUnique();
            
        builder.Entity<Expense>()
            .HasIndex(e => e.TenantId);
        builder.Entity<Expense>()
            .HasIndex(e => new { e.TenantId, e.ExpenseDate });
            
        builder.Entity<LoyaltyProgram>()
            .HasIndex(e => e.TenantId);
            
        builder.Entity<LoyaltyTransaction>()
            .HasIndex(e => e.CustomerId);
            
        builder.Entity<Payment>()
            .HasIndex(e => e.OrderId);
            
        builder.Entity<AuditLog>()
            .HasIndex(e => e.TenantId);
        builder.Entity<AuditLog>()
            .HasIndex(e => e.CreatedAt);
        builder.Entity<AuditLog>()
            .HasIndex(e => new { e.EntityType, e.EntityId });
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SetTenantIdForNewEntities();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        SetTenantIdForNewEntities();
        return base.SaveChanges();
    }

    private void SetTenantIdForNewEntities()
    {
        if (CurrentTenantId == null) return;

        var tenantEntities = ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added)
            .Select(e => e.Entity)
            .OfType<Domain.Common.TenantEntity>();

        foreach (var entity in tenantEntities)
        {
            if (entity.TenantId == Guid.Empty)
            {
                entity.TenantId = CurrentTenantId.Value;
            }
        }
    }
}
