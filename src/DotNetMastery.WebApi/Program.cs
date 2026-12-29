using System.Threading.RateLimiting;
using DotNetMastery.WebApi.Middleware;
using DotNetMastery.WebApi.Security;
using DotNetMastery.WebApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. Service Registrations (DI Container)
// ==========================================

// Add Controllers & OpenAPI
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Container Graceful Shutdown: allow in-flight HTTP requests to drain on SIGTERM
builder.Services.Configure<HostOptions>(options =>
{
    options.ShutdownTimeout = TimeSpan.FromSeconds(15);
});

// Container & Kubernetes Health Probes (/health/live and /health/ready)
builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy("Web API is ready to accept traffic."), tags: ["ready"]);

// Register OAuth / JWT Token Service
var jwtTokenService = new JwtTokenService();
builder.Services.AddSingleton(jwtTokenService);

// Register Authentication with JWT Bearer
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; // Set to true in production
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = jwtTokenService.SigningKey,
        ValidateIssuer = true,
        ValidIssuer = jwtTokenService.Issuer,
        ValidateAudience = true,
        ValidAudience = jwtTokenService.Audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

// Register DI Lifecycles Demonstration
builder.Services.AddTransient<ITransientOperation, OperationService>();
builder.Services.AddScoped<IScopedOperation, OperationService>();
builder.Services.AddSingleton<ISingletonOperation, OperationService>();

// CORS Configuration: Insecure vs Secure Policies
builder.Services.AddCors(options =>
{
    // ❌ Insecure policy: allows any origin, method, header
    options.AddPolicy("InsecurePolicy", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });

    // ✅ Secure policy: explicitly restricted origins, methods, and headers
    options.AddPolicy("SecurePolicy", policy =>
    {
        policy.WithOrigins("https://myapp.com", "https://admin.myapp.com", "http://localhost:3000")
              .WithMethods("GET", "POST", "PUT", "DELETE")
              .WithHeaders("Content-Type", "Authorization", CorrelationIdMiddleware.CorrelationIdHeader)
              .AllowCredentials();
    });
});

// Native Rate Limiting (.NET 7+)
builder.Services.AddRateLimiter(rateLimiterOptions =>
{
    rateLimiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Fixed Window Limiter: permits 10 requests per 10-second window
    rateLimiterOptions.AddFixedWindowLimiter("fixed", options =>
    {
        options.PermitLimit = 10;
        options.Window = TimeSpan.FromSeconds(10);
        options.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        options.QueueLimit = 2;
    });

    // Sliding Window Limiter: 10 requests across 10 seconds divided into 2 segments
    rateLimiterOptions.AddSlidingWindowLimiter("sliding", options =>
    {
        options.PermitLimit = 10;
        options.Window = TimeSpan.FromSeconds(10);
        options.SegmentsPerWindow = 2;
        options.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        options.QueueLimit = 2;
    });
});

var app = builder.Build();

// ==========================================
// 2. HTTP Request Pipeline (Middleware Ordering)
// ==========================================

// 1. Exception handling & Developer tooling
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// 2. HTTPS Redirection
app.UseHttpsRedirection();

// 3. OWASP Security Headers (Defense-in-Depth)
app.UseMiddleware<SecurityHeadersMiddleware>();

// 4. Routing
app.UseRouting();

// 5. CORS
app.UseCors("SecurePolicy");

// 6. Rate Limiting
app.UseRateLimiter();

// 7. Authentication & Authorization (Order is critical: AuthN before AuthZ)
app.UseAuthentication();
app.UseAuthorization();

// 8. Custom Correlation ID Middleware
app.UseMiddleware<CorrelationIdMiddleware>();

// 9. Map Endpoints
app.MapControllers();

// Container Liveness & Readiness Probes (Kubernetes / Docker / ECS)
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

// Rate-limited demo endpoints
app.MapGet("/api/rate-limited/fixed", () => Results.Ok(new { message = "Fixed window rate-limited endpoint reached successfully." }))
   .RequireRateLimiting("fixed");

app.MapGet("/api/rate-limited/sliding", () => Results.Ok(new { message = "Sliding window rate-limited endpoint reached successfully." }))
   .RequireRateLimiting("sliding");

app.MapGet("/", () => Results.Ok(new
{
    title = ".NET Mastery API",
    status = "Healthy",
    features = new[] { "OAuth2/OIDC", "OWASP_Headers", "CorrelationId", "RateLimiting", "DILifecycles", "ModelValidation", "SecureCORS", "HealthChecks", "DockerReady" }
}));

app.Run();

/// <summary>
/// Entry-point marker class exposed for <c>WebApplicationFactory&lt;Program&gt;</c> in integration tests.
/// </summary>
public partial class Program { }
