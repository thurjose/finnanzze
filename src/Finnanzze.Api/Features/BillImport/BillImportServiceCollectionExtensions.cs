namespace Finnanzze.Api.Features.BillImport;

public static class BillImportServiceCollectionExtensions
{
    public static IServiceCollection AddBillImport(this IServiceCollection services) =>
        services.AddScoped<BillImportService>();
}
