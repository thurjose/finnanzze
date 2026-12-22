namespace Finnanzze.Api.Features.Rules;

public static class RulesServiceCollectionExtensions
{
    /// <summary>The categorization rules and the mapping of Pluggy's categories. Needs AddPluggy first.</summary>
    public static IServiceCollection AddRules(this IServiceCollection services)
    {
        services.AddSingleton<PluggyCategoryCatalogue>();
        services.AddScoped<TransactionCategorizer>();
        services.AddScoped<CategoryRuleService>();
        services.AddScoped<CategoryMappingService>();

        return services;
    }
}
