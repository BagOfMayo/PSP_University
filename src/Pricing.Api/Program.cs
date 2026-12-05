using Microsoft.AspNetCore.Authentication.JwtBearer;
using Pricing.Api.Auth;
using Pricing.Application;
using Pricing.Application.Repositories;
using Pricing.Domain;
using Pricing.Domain.Discounts;
using Pricing.Infrastructure;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

string databaseFile = builder.Configuration["Database:Path"] ?? "pricing.db";
if (!Path.IsPathRooted(databaseFile))
{
    databaseFile = Path.Combine(builder.Environment.ContentRootPath, databaseFile);
}

SqliteDatabase database = new SqliteDatabase("Data Source=" + databaseFile);
database.EnsureCreated();
database.SeedIfEmpty();


List<IDiscountRule> discountRules = new List<IDiscountRule>();
discountRules.Add(new VolumeDiscountRule());
discountRules.Add(new LoyaltyDiscountRule());
discountRules.Add(new CouponDiscountRule());
discountRules.Add(new FirstOrderDiscountRule());
PricingEngine engine = new PricingEngine(discountRules);

JwtSettings jwtSettings = JwtSettings.FromConfiguration(builder.Configuration);

builder.Services.AddSingleton(database);
builder.Services.AddSingleton(engine);
builder.Services.AddSingleton(jwtSettings);
builder.Services.AddSingleton<TokenIssuer>();
builder.Services.AddScoped<IPricingDataRepository, SqlitePricingDataRepository>();
builder.Services.AddScoped<IInvoiceRepository, SqliteInvoiceRepository>();
builder.Services.AddScoped<IUserRepository, SqliteUserRepository>();
builder.Services.AddScoped<InvoiceService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<TenantSettingsService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(ConfigureJwtBearer);
builder.Services.AddAuthorization();
builder.Services.AddControllers();

WebApplication app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

void ConfigureJwtBearer(JwtBearerOptions options)
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = jwtSettings.CreateValidationParameters();
}
