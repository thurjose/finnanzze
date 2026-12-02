using Finnanzze.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddHealthChecks().AddDbContextCheck<FinnanzzeDbContext>();

var app = builder.Build();

app.MapControllers();
app.MapHealthChecks("/health");

await app.RunAsync();
