using Pricing.Application;
using Pricing.Application.Repositories;
using Pricing.Domain;
using Pricing.Domain.Discounts;
using Pricing.Infrastructure;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

string databaseFile = Path.Combine(builder.Environment.ContentRootPath, "pricing.db");
SqliteDatabase database = new SqliteDatabase("Data Source=" + databaseFile);
database.EnsureCreated();
database.SeedIfEmpty();


List<IDiscountRule> discountRules = new List<IDiscountRule>();
discountRules.Add(new VolumeDiscountRule());
discountRules.Add(new LoyaltyDiscountRule());
discountRules.Add(new CouponDiscountRule());
PricingEngine engine = new PricingEngine(discountRules);

builder.Services.AddSingleton(database);
builder.Services.AddSingleton(engine);
builder.Services.AddScoped<IPricingDataRepository, SqlitePricingDataRepository>();
builder.Services.AddScoped<IInvoiceRepository, SqliteInvoiceRepository>();
builder.Services.AddScoped<InvoiceService>();
builder.Services.AddControllers();

WebApplication app = builder.Build();
app.MapControllers();
app.Run();
