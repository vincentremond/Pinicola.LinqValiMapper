using Microsoft.AspNetCore.Http.HttpResults;
using Pinicola.LinqValiMapper.AspNetCore;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Samples.Api.Domain;
using Pinicola.LinqValiMapper.Samples.Api.Dto;

namespace Pinicola.LinqValiMapper.Samples.Api.Endpoints;

public static class CheckoutsEndpoints
{
    public static IEndpointRouteBuilder MapCheckoutsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/checkouts");

        group.MapPost(
            "/",
            (
                ProcessCheckoutDto dto,
                IValiMapperDispatcher dispatcher,
                CancellationToken cancellationToken
            ) =>
                dispatcher
                    .ValiMap<ProcessCheckoutDto, ProcessCheckout>(dto, cancellationToken)
                    .ToResult(checkout => TypedResults.Created($"/api/checkouts/{checkout.CheckoutId}", checkout))
        );

        group.MapPost(
            "/preview",
            async Task<Results<Ok<ProcessCheckout>, ValidationProblem>> (
                ProcessCheckoutDto dto,
                IValiMapper<ProcessCheckoutDto, ProcessCheckout> mapper,
                CancellationToken cancellationToken
            ) =>
                await mapper.ValiMap(dto, cancellationToken) switch
                {
                    Mapped<ProcessCheckout> mapped => TypedResults.Ok(mapped.Value),
                    Failed failed => failed.ToValidationProblem(detail: "Checkout preview validation failed."),
                }
        );

        return app;
    }
}
