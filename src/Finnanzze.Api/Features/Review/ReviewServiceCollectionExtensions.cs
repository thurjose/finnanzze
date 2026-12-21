namespace Finnanzze.Api.Features.Review;

public static class ReviewServiceCollectionExtensions
{
    public static IServiceCollection AddReview(this IServiceCollection services)
    {
        services.AddScoped<TransactionMerger>();
        services.AddScoped<ReviewService>();

        return services;
    }
}
