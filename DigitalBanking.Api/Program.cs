using DigitalBanking.Api.Data;
using DigitalBanking.Api.Services;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

// This is where the whole app wakes up and gets wired together!
var builder = WebApplication.CreateBuilder(args);

// 1. Tell ASP.NET Core to use my Controllers.
builder.Services.AddControllers();

// 2. Hook up SQLite (it saves everything in one tiny local file: banking.db).
builder.Services.AddDbContext<BankingDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// 3. Dependency Injection: whenever something asks for IBankingService, give it BankingService.
builder.Services.AddScoped<IBankingService, BankingService>();

// 4. Turn on OpenAPI so Scalar can build a nice page to test my endpoints.
builder.Services.AddOpenApi();

var app = builder.Build();

// Create the SQLite database & tables automatically on first run — zero setup hassle!
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BankingDbContext>();
    db.Database.EnsureCreated();
}

// In Development, open Scalar at: http://localhost:5000/scalar/v1
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.Title = "Simple Digital Banking API";
    });
}

// Map all my [Route] controller endpoints and start listening!
app.MapControllers();

app.Run();
