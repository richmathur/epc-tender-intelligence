
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Register services
builder.Services.AddOpenApi();
builder.Services.AddControllers();

// CORS configuration
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularApp", policy =>
    {
        policy.WithOrigins(
            "http://localhost:4200",
            "http://localhost:4300",
            "https://epc-tender-intelligence.vercel.app"
        )
        .AllowAnyHeader()
        .AllowAnyMethod();
    });
});

// Cache and HTTP clients
builder.Services.AddMemoryCache();

builder.Services.AddHttpClient<
    TenderApi.Services.TenderSearchService>();

builder.Services.AddHttpClient<
    TenderApi.Services.OllamaService>();

// Rate limiting
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
        PartitionedRateLimiter.Create<HttpContext, string>(context =>
        {
            if (!context.Request.Path.Equals(
                "/api/tenders/search",
                StringComparison.OrdinalIgnoreCase))
            {
                return RateLimitPartition.GetNoLimiter("other");
            }

            return RateLimitPartition.GetFixedWindowLimiter(
                "search-minute",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                });
        }),

        PartitionedRateLimiter.Create<HttpContext, string>(context =>
        {
            if (!context.Request.Path.Equals(
                "/api/tenders/search",
                StringComparison.OrdinalIgnoreCase))
            {
                return RateLimitPartition.GetNoLimiter("other");
            }

            return RateLimitPartition.GetFixedWindowLimiter(
                "search-day",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 20,
                    Window = TimeSpan.FromDays(1),
                    QueueLimit = 0
                });
        })
    );
});

var app = builder.Build();

// Development configuration
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseHttpsRedirection();
}

app.UseRouting();

app.UseCors("AngularApp");

app.UseRateLimiter();

// Backend status endpoint
app.MapGet("/", () => Results.Ok(new
{
    application = "EPC Tender Intelligence API",
    status = "Running"
}));

// Render health check endpoint
app.MapGet("/health", () => Results.Ok(new
{
    status = "Healthy"
}));

app.MapControllers();

app.Run();
