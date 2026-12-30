using System.Text.Json.Serialization;
using ezybuy.services;
using Microsoft.EntityFrameworkCore;
using ezybuy.Data;
using ezybuy.Middlewares;
using ezybuy.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Scoped (one per request) to match the lifetime of AppDbContext.
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<AuthRateLimits>();
builder.Services.AddRateLimiter(AuthRateLimits.Configure);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IConfiguration>((options, configuration) =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = TokenService.ValidationParameters(configuration);
    });

// Every endpoint needs a login unless it is marked [AllowAnonymous].
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString(
            "DefaultConnection"
        )
    )
);

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Usage: dotnet run -- make-admin someone@example.com
if (args is ["make-admin", var adminEmail])
{
    using var scope = app.Services.CreateScope();
    var promoted = await scope.ServiceProvider.GetRequiredService<IAuthService>().MakeAdmin(adminEmail);
    Console.WriteLine(promoted ? $"{adminEmail} is now an admin." : $"No account found for {adminEmail}.");
    Environment.ExitCode = promoted ? 0 : 1;
    return;
}

// Stop now, with a clear message, rather than on the first login.
TokenService.SigningKey(app.Configuration);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseMiddleware<LoggingMiddleware>();
app.UseMiddleware<ExceptionMiddleware>();

app.UseHttpsRedirection();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
