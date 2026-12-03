using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.AspNetCore;

public static class ValiMapperHttpResultsExtensions
{
    extension(Failed failed)
    {
        public ValidationProblem ToValidationProblem(
            string? detail = null,
            string? instance = null,
            string? title = null,
            string? type = null,
            IDictionary<string, object?>? extensions = null
        )
        {
            ArgumentNullException.ThrowIfNull(failed);

            return TypedResults.ValidationProblem(
                failed.ToDictionary(),
                detail: detail,
                instance: instance,
                title: title,
                type: type,
                extensions: extensions
            );
        }
    }

    extension<TOut>(ValiMapResult<TOut> result)
    {
        public Results<TSuccess, ValidationProblem> ToResult<TSuccess>(Func<TOut, TSuccess> onMapped)
            where TSuccess : IResult
        {
            ArgumentNullException.ThrowIfNull(onMapped);

            return result switch
            {
                Mapped<TOut> mapped => onMapped(mapped.Value),
                Failed failed => failed.ToValidationProblem(),
            };
        }

        public async ValueTask<Results<TSuccess, ValidationProblem>> ToResult<TSuccess>(
            Func<TOut, Task<TSuccess>> onMapped
        )
            where TSuccess : IResult
        {
            ArgumentNullException.ThrowIfNull(onMapped);

            return result switch
            {
                Mapped<TOut> mapped => await onMapped(mapped.Value),
                Failed failed => failed.ToValidationProblem(),
            };
        }

        [OverloadResolutionPriority(1)]
        public async ValueTask<Results<TSuccess, ValidationProblem>> ToResult<TSuccess>(
            Func<TOut, ValueTask<TSuccess>> onMapped
        )
            where TSuccess : IResult
        {
            ArgumentNullException.ThrowIfNull(onMapped);

            return result switch
            {
                Mapped<TOut> mapped => await onMapped(mapped.Value),
                Failed failed => failed.ToValidationProblem(),
            };
        }
    }

    extension<TOut>(ValueTask<ValiMapResult<TOut>> resultTask)
    {
        public async ValueTask<Results<TSuccess, ValidationProblem>> ToResult<TSuccess>(
            Func<TOut, TSuccess> onMapped
        )
            where TSuccess : IResult
        {
            ArgumentNullException.ThrowIfNull(onMapped);

            var result = await resultTask;
            return result.ToResult(onMapped);
        }

        public async ValueTask<Results<TSuccess, ValidationProblem>> ToResult<TSuccess>(
            Func<TOut, Task<TSuccess>> onMapped
        )
            where TSuccess : IResult
        {
            ArgumentNullException.ThrowIfNull(onMapped);

            var result = await resultTask;
            return await result.ToResult(onMapped);
        }

        [OverloadResolutionPriority(1)]
        public async ValueTask<Results<TSuccess, ValidationProblem>> ToResult<TSuccess>(
            Func<TOut, ValueTask<TSuccess>> onMapped
        )
            where TSuccess : IResult
        {
            ArgumentNullException.ThrowIfNull(onMapped);

            var result = await resultTask;
            return await result.ToResult(onMapped);
        }
    }
}
