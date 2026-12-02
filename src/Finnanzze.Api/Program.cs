using Finnanzze.Api.Common;
using Finnanzze.Api.Data;
using Finnanzze.Api.Demo;
using Finnanzze.Api.Features.Accounts;
using Finnanzze.Api.Features.Categories;
using Finnanzze.Api.Features.Transactions;
using Finnanzze.Api.Features.Transfers;
using Finnanzze.Api.Users;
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
builder.Services.AddScoped<ICurrentUser, DevelopmentUser>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<TransactionService>();
builder.Services.AddScoped<TransferService>();
builder.Services.AddHealthChecks().AddDbContextCheck<FinnanzzeDbContext>();

var app = builder.Build();

if (args is [SeedDemoCommand.Name])
{
    return await SeedDemoCommand.RunAsync(app.Services);
}

// First, so that it also measures and records the requests that end in an error
app.UseSerilogRequestLogging(options => options.Logger = app.Services.GetRequiredService<Serilog.ILogger>());
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapControllers();
app.MapHealthChecks("/health");

await app.RunAsync();

return 0;
