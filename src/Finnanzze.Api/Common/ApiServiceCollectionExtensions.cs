using System.Text.Json;
using System.Text.Json.Serialization;
using Finnanzze.Api.Security;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace Finnanzze.Api.Common;

public static class ApiServiceCollectionExtensions
{
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        services.AddControllers(options =>
            {
                options.Filters.Add<AntiforgeryFilter>();
                options.Filters.Add<ValidationFilter>();

                // FluentValidation decides what an empty text means, and the JSON options reject missing fields
                options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

                // The API only speaks application/json, which also keeps the generated types short
                options.OutputFormatters.RemoveType<StringOutputFormatter>();
                options.OutputFormatters.OfType<SystemTextJsonOutputFormatter>().Single().SupportedMediaTypes.Remove("text/json");
                options.InputFormatters.OfType<SystemTextJsonInputFormatter>().Single().SupportedMediaTypes.Remove("text/json");
            })
            .AddJsonOptions(options => ConfigureJson(options.JsonSerializerOptions));

        // The OpenAPI document reads these options, and not the ones of the controllers
        services.ConfigureHttpJsonOptions(options => ConfigureJson(options.SerializerOptions));

        services.Configure<ApiBehaviorOptions>(options => options.InvalidModelStateResponseFactory = context =>
        {
            // The original messages are dropped, because they may repeat what was sent
            var problem = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>()
                .CreateProblemDetails(context.HttpContext, StatusCodes.Status400BadRequest);
            problem.Extensions[ProblemCodes.Extension] = ProblemCodes.Malformed;

            return new BadRequestObjectResult(problem);
        });

        services.AddValidatorsFromAssemblyContaining<Program>();
        services.AddProblemDetails();
        services.AddExceptionHandler<UnexpectedExceptionHandler>();
        services.AddOpenApi();

        return services;
    }

    private static void ConfigureJson(JsonSerializerOptions options)
    {
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        options.NumberHandling = JsonNumberHandling.Strict;
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
        options.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    }
}
