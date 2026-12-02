using Finnanzze.Api.Data;
using Finnanzze.Api.Demo;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddHealthChecks().AddDbContextCheck<FinnanzzeDbContext>();

var app = builder.Build();

if (args is [SeedDemoCommand.Name])
{
    return await SeedDemoCommand.RunAsync(app.Services);
}

app.MapControllers();
app.MapHealthChecks("/health");

await app.RunAsync();

return 0;
