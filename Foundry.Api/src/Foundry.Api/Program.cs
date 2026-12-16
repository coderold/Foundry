using Foundry.Api.Auth;
using Foundry.Api.Endpoints;
using Foundry.Application;
using Foundry.Infrastructure;
using Foundry.Infrastructure.Jobs;
using Foundry.Infrastructure.Persistence;
using Hangfire;using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ── Options ──────────────────────────────────────────────────────────────────
builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(JwtOptions.Section));

// ── Application + Infrastructure layers ──────────────────────────────────────
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// ── GitHub OAuth ──────────────────────────────────────────────────────────────
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        var jwtSection = builder.Configuration.GetSection(JwtOptions.Section);
        var secret = jwtSection["Secret"]
            ?? throw new InvalidOperationException("Jwt:Secret is required.");

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSection["Issuer"] ?? "foundry-api",
            ValidAudience = jwtSection["Audience"] ?? "foundry-extension",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret))
        };
    })
    .AddGitHub(options =>
    {
        options.ClientId = builder.Configuration["GitHub:ClientId"]
            ?? throw new InvalidOperationException("GitHub:ClientId is required.");
        options.ClientSecret = builder.Configuration["GitHub:ClientSecret"]
            ?? throw new InvalidOperationException("GitHub:ClientSecret is required.");
        options.CallbackPath = "/api/auth/callback";
        options.Scope.Add("user:email");
    });

builder.Services.AddAuthorization();

// ── JWT service ───────────────────────────────────────────────────────────────
builder.Services.AddSingleton<JwtService>();

// ── Swagger ───────────────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Foundry API",
        Version = "v1",
        Description = "Backend for the Foundry .NET learning platform."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Enter your JWT token",
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        BearerFormat = "JWT",
        Scheme = "bearer"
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
            []
        }
    });
});

var app = builder.Build();

// ── Auto-migrate on startup ───────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var seederLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    await db.Database.MigrateAsync();
    await CurriculumSeeder.SeedAsync(db, seederLogger);
}

// ── Middleware ────────────────────────────────────────────────────────────────
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

// ── Hangfire dashboard (dev only) ─────────────────────────────────────────────
if (app.Environment.IsDevelopment())
{
    app.UseHangfireDashboard("/hangfire");
}

// ── Schedule recurring jobs ───────────────────────────────────────────────────
RecurringJob.AddOrUpdate<NightlyStreakJob>(
    recurringJobId: "nightly-streak-recalculation",
    methodCall: job => job.RunAsync(),
    cronExpression: "0 1 * * *",   // 01:00 UTC daily — after most timezones' midnight
    options: new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc });

// ── Endpoints ─────────────────────────────────────────────────────────────────
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }))
   .WithName("Health")
   .WithTags("Health");

app.MapAuthEndpoints();
app.MapEnrollmentEndpoints();
app.MapTimelineEndpoints();
app.MapTaskEndpoints();
app.MapStreakEndpoints();

app.Run();

public partial class Program { }
