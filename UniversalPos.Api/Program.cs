using System.Text;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using UniversalPos.Api.Swagger;
using UniversalPos.Api.Validators;
using UniversalPos.Infrastructure;
using UniversalPos.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();

// Add FluentValidation
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<CreateProductRequestValidator>();

// Add Infrastructure services (DbContext, Tenant Service)
builder.Services.AddInfrastructure(builder.Configuration);

// JWT Authentication
var jwtSecret = builder.Configuration["Jwt:Secret"] ?? "YourSuperSecretKeyThatIsAtLeast32CharactersLong!";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "UniversalPos";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "UniversalPosApi";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

// Configure OpenAPI/Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "UniversalPos API",
        Version = "v1",
        Description = "Multi-tenant POS/ERP System API"
    });
    
    // Add Tenant ID header parameter
    options.OperationFilter<TenantIdHeaderOperationFilter>();
    
    // Add JWT authentication
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "UniversalPos API v1");
        options.RoutePrefix = string.Empty; // Swagger at root
    });
}
app.UseCors("AllowAll");
app.UseHttpsRedirection();

// Add Tenant Middleware
app.UseInfrastructure();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Ensure database is created and seeded (for development)
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    
    // Apply pending migrations
    await dbContext.Database.MigrateAsync();
    
    // Seed SuperAdmin if not exists
    if (!dbContext.Users.Any(u => u.Role == UniversalPos.Domain.Entities.UserRole.SuperAdmin))
    {
        var superAdmin = new UniversalPos.Domain.Entities.User
        {
            Email = "admin@universalpos.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
            Name = "Super Admin",
            Role = UniversalPos.Domain.Entities.UserRole.SuperAdmin,
            IsActive = true
        };
        dbContext.Users.Add(superAdmin);
        await dbContext.SaveChangesAsync();
        Console.WriteLine("SuperAdmin created: admin@universalpos.com / Admin@123");
    }
    
    // Seed default subscription plans if not exist
    if (!dbContext.SubscriptionPlans.Any())
    {
        var plans = new[]
        {
            new UniversalPos.Domain.Entities.SubscriptionPlan
            {
                Name = "Free",
                Description = "Perfect for trying out UniversalPOS",
                MonthlyPrice = 0,
                YearlyPrice = 0,
                MaxUsers = 1,
                MaxBranches = 1,
                MaxProducts = 50,
                MaxOrdersPerMonth = 100,
                TrialDays = 0,
                HasReports = false,
                HasAdvancedInventory = false,
                HasMultipleBranches = false,
                HasCustomerManagement = true,
                HasBarcodeScanner = true,
                HasReceiptPrinting = true,
                HasEmailSupport = false,
                SortOrder = 0,
                IsActive = true
            },
            new UniversalPos.Domain.Entities.SubscriptionPlan
            {
                Name = "Starter",
                Description = "Great for small businesses",
                MonthlyPrice = 29.99m,
                YearlyPrice = 299.99m,
                MaxUsers = 3,
                MaxBranches = 1,
                MaxProducts = 500,
                MaxOrdersPerMonth = 1000,
                TrialDays = 14,
                HasReports = true,
                HasAdvancedInventory = false,
                HasMultipleBranches = false,
                HasCustomerManagement = true,
                HasBarcodeScanner = true,
                HasReceiptPrinting = true,
                HasEmailSupport = true,
                SortOrder = 1,
                IsActive = true
            },
            new UniversalPos.Domain.Entities.SubscriptionPlan
            {
                Name = "Professional",
                Description = "For growing businesses",
                MonthlyPrice = 79.99m,
                YearlyPrice = 799.99m,
                MaxUsers = 10,
                MaxBranches = 3,
                MaxProducts = 5000,
                MaxOrdersPerMonth = 10000,
                TrialDays = 14,
                HasReports = true,
                HasAdvancedInventory = true,
                HasMultipleBranches = true,
                HasCustomerManagement = true,
                HasSupplierManagement = true,
                HasBarcodeScanner = true,
                HasReceiptPrinting = true,
                HasEmailSupport = true,
                HasPhoneSupport = true,
                SortOrder = 2,
                IsActive = true
            },
            new UniversalPos.Domain.Entities.SubscriptionPlan
            {
                Name = "Enterprise",
                Description = "For large operations",
                MonthlyPrice = 199.99m,
                YearlyPrice = 1999.99m,
                MaxUsers = 50,
                MaxBranches = 20,
                MaxProducts = 50000,
                MaxOrdersPerMonth = 100000,
                TrialDays = 30,
                HasReports = true,
                HasAdvancedInventory = true,
                HasMultipleBranches = true,
                HasCustomerManagement = true,
                HasSupplierManagement = true,
                HasPurchaseOrders = true,
                HasExpenseTracking = true,
                HasApiAccess = true,
                HasBarcodeScanner = true,
                HasReceiptPrinting = true,
                HasEmailSupport = true,
                HasPhoneSupport = true,
                HasPrioritySupport = true,
                SortOrder = 3,
                IsActive = true
            }
        };
        
        dbContext.SubscriptionPlans.AddRange(plans);
        await dbContext.SaveChangesAsync();
        Console.WriteLine("Default subscription plans seeded.");
    }
}

app.Run();
