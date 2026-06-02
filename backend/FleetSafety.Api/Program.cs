// Program.cs is ASP.NET Core's entry point — equivalent to main() in other languages.
// The 'top-level statements' syntax (no class/method wrapper) is a C# 9+ feature.

using FleetSafety.Api.Data;
using FleetSafety.Core.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ============================================================================
// 1. Register services (Dependency Injection container)
// ============================================================================

// Add MVC controllers (handles routing to our Controller classes)
builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        // Serialize enums as strings ("Speeding") not integers (0) in JSON responses
        opts.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter());
    });

// Swagger / OpenAPI — generates interactive docs at /swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Fleet Safety API", Version = "v1" });
});

// EF Core with SQLite
builder.Services.AddDbContext<FleetDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Register the rules engine as a singleton — it's stateless so one instance is fine.
// 'Singleton' = created once for the app lifetime (like @Singleton in Spring).
builder.Services.AddSingleton<RulesConfig>();
builder.Services.AddSingleton<EventProcessorService>();

// CORS — allow the React dev server (localhost:5173) to call this API
builder.Services.AddCors(opts =>
{
    opts.AddPolicy("ReactDevServer", policy =>
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// ============================================================================
// 2. Build the app and configure the HTTP pipeline (middleware)
// ============================================================================

var app = builder.Build();

// Auto-apply pending migrations on startup (convenient for dev/demo)
// In production you'd run migrations as a separate deployment step.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FleetDbContext>();
    db.Database.Migrate();
}

// Always enable Swagger for local dev/demo
app.UseSwagger();
app.UseSwaggerUI();

app.UseCors("ReactDevServer");
app.UseAuthorization();
app.MapControllers();

app.Run();
