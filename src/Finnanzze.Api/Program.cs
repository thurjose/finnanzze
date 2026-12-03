using Finnanzze.Api.Commands;
using Finnanzze.Api.Common;
using Finnanzze.Api.Data;
using Finnanzze.Api.Features.Accounts;
using Finnanzze.Api.Features.Auth;
using Finnanzze.Api.Features.Categories;
using Finnanzze.Api.Features.CreditCards;
using Finnanzze.Api.Features.Installments;
using Finnanzze.Api.Features.Notifications;
using Finnanzze.Api.Features.Preferences;
using Finnanzze.Api.Features.Summary;
using Finnanzze.Api.Features.Transactions;
using Finnanzze.Api.Features.Transfers;
using Finnanzze.Api.Security;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Formatting.Compact;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog(
    (services, logger) => logger
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console(new RenderedCompactJsonFormatter()),
    preserveStaticLogger: true);

builder.Services.AddApi();
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddSecurity(builder.Configuration, builder.Environment);
builder.Services.AddNotifications(builder.Configuration);
builder.Services.AddSingleton<SetupCode>();
builder.Services.AddScoped<SetupService>();
builder.Services.AddScoped<LoginService>();
builder.Services.AddScoped<TwoFactorService>();
builder.Services.AddScoped<PasswordResetService>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<BillAssigner>();
builder.Services.AddScoped<CreditCardService>();
builder.Services.AddScoped<InstallmentService>();
builder.Services.AddScoped<SummaryService>();
builder.Services.AddScoped<PreferencesService>();
builder.Services.AddScoped<TransactionService>();
builder.Services.AddScoped<TransferService>();
builder.Services.AddScoped<TransferUndoer>();
builder.Services.AddHealthChecks().AddDbContextCheck<FinnanzzeDbContext>();

var app = builder.Build();

switch (args)
{
    case [SeedDemoCommand.Name]:
        return await SeedDemoCommand.RunAsync(app.Services, Console.Out);
    case [ResetAccessCommand.Name]:
        return await ResetAccessCommand.RunAsync(app.Services, Console.Out);
    case [VapidKeysCommand.Name]:
        return await VapidKeysCommand.RunAsync(Console.Out);
}

// First, so that it also measures and records the requests that end in an error
app.UseSerilogRequestLogging(options => options.Logger = app.Services.GetRequiredService<Serilog.ILogger>());
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSecurityHeaders();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}
else
{
    app.UseHsts();
}

app.UseFrontEndFiles();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

// Every endpoint requires a session, except the ones marked with AllowAnonymous
app.MapControllers().RequireAuthorization();
app.MapHealthChecks("/health");
app.MapFrontEndPages();

await app.RunAsync();

return 0;
