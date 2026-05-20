using Microsoft.AspNetCore.OpenApi;
using Scalar.AspNetCore;
using BackEnd.DTOs;
using BackEnd.Services;
using BackEnd.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi(options =>
{
    // current workaround for port forwarding in codespaces
    // https://github.com/dotnet/aspnetcore/issues/57332
    options.AddDocumentTransformer((document, context, ct) =>
    {
        document.Servers = [];
        return Task.CompletedTask;
    });
});

// Register Fund Transfer Services
builder.Services.AddSingleton<IOtpService, OtpService>();
builder.Services.AddSingleton<IAuditLogger, AuditLogger>();
builder.Services.AddSingleton<IFundTransferService, FundTransferService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder =>
    {
        builder.AllowAnyOrigin()
               .AllowAnyMethod()
               .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");

// Add global error handling middleware
app.UseMiddleware<ErrorHandlingMiddleware>();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

// ============================================
// Fund Transfer Endpoints
// ============================================

/// <summary>
/// Initiate a fund transfer (generates OTP)
/// </summary>
app.MapPost("/api/transfers/initiate", async (FundTransferRequest request, IFundTransferService service) =>
{
    if (string.IsNullOrWhiteSpace(request.RequestId))
        return Results.BadRequest(new { error = "RequestId is required for idempotency" });

    if (request.Amount <= 0)
        return Results.BadRequest(new { error = "Amount must be greater than zero" });

    var response = await service.InitiateTransferAsync(request);
    return Results.Ok(response);
})
.WithName("InitiateFundTransfer")
.WithOpenApi()
.WithDescription("Initiate a fund transfer and receive OTP for confirmation");

/// <summary>
/// Confirm transfer with OTP validation
/// </summary>
app.MapPost("/api/transfers/confirm", async (OtpValidationRequest request, IFundTransferService service) =>
{
    if (string.IsNullOrWhiteSpace(request.RequestId))
        return Results.BadRequest(new { error = "RequestId is required" });

    if (string.IsNullOrWhiteSpace(request.OtpCode))
        return Results.BadRequest(new { error = "OtpCode is required" });

    if (request.OtpCode.Length != 6 || !request.OtpCode.All(char.IsDigit))
        return Results.BadRequest(new { error = "OtpCode must be a 6-digit number" });

    var response = await service.ConfirmTransferAsync(request.RequestId, request.OtpCode);
    return Results.Ok(response);
})
.WithName("ConfirmFundTransfer")
.WithOpenApi()
.WithDescription("Confirm fund transfer with OTP validation");

/// <summary>
/// Get transfer status
/// </summary>
app.MapGet("/api/transfers/{requestId}/status", async (string requestId, IFundTransferService service) =>
{
    if (string.IsNullOrWhiteSpace(requestId))
        return Results.BadRequest(new { error = "RequestId is required" });

    var response = await service.GetTransferStatusAsync(requestId);
    return Results.Ok(response);
})
.WithName("GetTransferStatus")
.WithOpenApi()
.WithDescription("Get the status of a fund transfer request");

/// <summary>
/// Generate OTP for verification (helper endpoint)
/// </summary>
app.MapPost("/api/otp/generate", async (string accountId, IOtpService otpService) =>
{
    if (string.IsNullOrWhiteSpace(accountId))
        return Results.BadRequest(new { error = "AccountId is required" });

    var (code, expiresAt) = await otpService.GenerateOtpAsync(accountId);
    return Results.Ok(new OtpResponse
    {
        AccountId = accountId,
        Status = "sent",
        ExpiryMinutes = 5
    });
})
.WithName("GenerateOTP")
.WithOpenApi()
.WithDescription("Generate OTP for account (for testing only - not for production)");



app.Run();

internal record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}