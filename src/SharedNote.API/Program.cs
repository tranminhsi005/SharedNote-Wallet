using System.Text;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

using SharedNote.API.Middleware;
using SharedNote.API.Services;

using SharedNote.Application.Extensions;
using SharedNote.Application.Interfaces;

using SharedNote.Infrastructure.Authentication;
using SharedNote.Infrastructure.Data;
using SharedNote.Infrastructure.Extensions;

var builder = WebApplication.CreateBuilder(args);

const string FrontendCorsPolicy = "FrontendCors";

// =====================================================
// 1. CORS
// =====================================================

var allowedOrigins = new List<string>();

// Chỉ cho phép các địa chỉ local trong Development.
if (builder.Environment.IsDevelopment())
{
    allowedOrigins.Add("http://localhost:5173");
    allowedOrigins.Add("https://localhost:5173");
    allowedOrigins.Add("http://127.0.0.1:5173");
    allowedOrigins.Add("https://127.0.0.1:5173");
}

// Domain frontend production được cấu hình bằng:
// Frontend__Origin trên Render.
var frontendOrigin =
    builder.Configuration["Frontend:Origin"];

if (!string.IsNullOrWhiteSpace(frontendOrigin))
{
    allowedOrigins.Add(
        frontendOrigin.Trim().TrimEnd('/'));
}

// Loại bỏ origin trùng nhau.
allowedOrigins = allowedOrigins
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToList();

builder.Services.AddCors(options =>
{
    options.AddPolicy(
        FrontendCorsPolicy,
        policy =>
        {
            if (allowedOrigins.Count > 0)
            {
                policy.WithOrigins(
                    allowedOrigins.ToArray());
            }

            policy
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials(); // Đã bổ sung AllowCredentials để hỗ trợ gửi kèm Token/Cookie từ frontend
        });
});

// =====================================================
// 2. Controllers và Validation
// =====================================================

builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidationFilter>();
});

builder.Services.AddScoped<ValidationFilter>();

// =====================================================
// 3. Exception Handling
// =====================================================

builder.Services.AddProblemDetails();

builder.Services.AddExceptionHandler<
    GlobalExceptionHandler>();

// =====================================================
// 4. Swagger / OpenAPI
// =====================================================

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc(
        "v1",
        new OpenApiInfo
        {
            Title = "SharedNote API",
            Version = "v1",
            Description =
                "Shared Note & To-Do List API"
        });

    options.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description =
                "Enter your JWT access token."
        });

    options.AddSecurityRequirement(
        new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type =
                            ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
});

// =====================================================
// 5. Application và Infrastructure
// =====================================================

builder.Services.AddApplication();

builder.Services.AddInfrastructure(
    builder.Configuration);

builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<
    ICurrentUserService,
    CurrentUserService>();

// =====================================================
// 6. JWT Configuration
// =====================================================

var jwtSettings =
    builder.Configuration
        .GetSection(JwtSettings.SectionName)
        .Get<JwtSettings>()
    ?? throw new InvalidOperationException(
        "JWT configuration is missing.");

if (string.IsNullOrWhiteSpace(jwtSettings.SecretKey))
{
    throw new InvalidOperationException(
        "JWT SecretKey is missing.");
}

if (jwtSettings.SecretKey.Length < 32)
{
    throw new InvalidOperationException(
        "JWT SecretKey must contain at least 32 characters.");
}

if (string.IsNullOrWhiteSpace(jwtSettings.Issuer))
{
    throw new InvalidOperationException(
        "JWT Issuer is missing.");
}

if (string.IsNullOrWhiteSpace(jwtSettings.Audience))
{
    throw new InvalidOperationException(
        "JWT Audience is missing.");
}

const string signingKeyId = "SharedNote-HS256-V1";

var jwtKey = new SymmetricSecurityKey(
    Encoding.UTF8.GetBytes(
        jwtSettings.SecretKey))
{
    KeyId = signingKeyId
};

// Không ghi JWT secret, hash của secret hoặc token ra console.

// =====================================================
// 7. Authentication
// =====================================================

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultForbidScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;

        options.SaveToken = false;

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,

                IssuerSigningKey = jwtKey,

                ValidateIssuer = true,

                ValidIssuer = jwtSettings.Issuer,

                ValidateAudience = true,

                ValidAudience = jwtSettings.Audience,

                ValidateLifetime = true,

                ClockSkew = TimeSpan.Zero,

                RequireSignedTokens = true,

                RequireExpirationTime = true
            };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                var logger = context.HttpContext
                    .RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("SharedNote.Jwt");

                // Chỉ ghi loại lỗi, không ghi token.
                logger.LogWarning(
                    "JWT authentication failed. Error type: {ErrorType}",
                    context.Exception.GetType().Name);

                return Task.CompletedTask;
            },

            OnTokenValidated = context =>
            {
                var logger = context.HttpContext
                    .RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("SharedNote.Jwt");

                logger.LogDebug(
                    "JWT token validated successfully.");

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// =====================================================
// 8. Build Application
// =====================================================

var app = builder.Build();

// =====================================================
// 9. Database Migration
// =====================================================

// Chỉ chạy tự động khi được bật rõ ràng bằng cấu hình.
// Mặc định tắt để tránh ứng dụng production tự sửa schema
// mỗi lần khởi động.

var applyMigrationsOnStartup =
    builder.Configuration.GetValue<bool>(
        "Database:ApplyMigrationsOnStartup");

if (applyMigrationsOnStartup)
{
    await using var migrationScope =
        app.Services.CreateAsyncScope();

    var db = migrationScope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    await db.Database.MigrateAsync();
}

// =====================================================
// 10. Exception Handler
// =====================================================

app.UseExceptionHandler();

// =====================================================
// 11. Swagger
// =====================================================

// Swagger chỉ bật trong Development.
// Có thể kiểm thử production qua endpoint health
// hoặc công cụ API riêng.

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "SharedNote API v1");

        options.RoutePrefix = "swagger";
    });

    // Render kết thúc HTTPS tại reverse proxy.
    // Chỉ dùng HTTPS redirection của ứng dụng local.
    app.UseHttpsRedirection();
}

// =====================================================
// 12. CORS, Authentication và Authorization
// =====================================================

app.UseCors(FrontendCorsPolicy);

app.UseAuthentication();

app.UseAuthorization();

// =====================================================
// 13. Health Check
// =====================================================

// Kiểm tra ứng dụng đã chạy hay chưa.
// Render sẽ dùng endpoint này để Health Check.
app.MapGet("/health", () =>
    Results.Ok(new { status = "healthy" }))
    .AllowAnonymous();

// Kiểm tra riêng kết nối database.
app.MapGet("/ready", async Task<IResult> (
    AppDbContext db,
    CancellationToken cancellationToken) =>
{
    try
    {
        bool connected = await db.Database.CanConnectAsync(
            cancellationToken);

        if (connected)
        {
            return Results.Ok(new
            {
                status = "ready",
                database = "connected"
            });
        }

        return Results.Problem(
            statusCode: StatusCodes.Status503ServiceUnavailable,
            title: "Database unavailable");
    }
    catch
    {
        return Results.Problem(
            statusCode: StatusCodes.Status503ServiceUnavailable,
            title: "Database unavailable");
    }
}).AllowAnonymous();

// =====================================================
// 14. Map API Controllers
// =====================================================

app.MapControllers();

app.Run();