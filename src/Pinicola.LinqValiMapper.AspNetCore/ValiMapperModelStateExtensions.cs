using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.AspNetCore;

public static class ValiMapperModelStateExtensions
{
    extension(Failed failed)
    {
        public void AddToModelState(ModelStateDictionary modelState, string? prefix = null)
        {
            ArgumentNullException.ThrowIfNull(failed);
            ArgumentNullException.ThrowIfNull(modelState);

            foreach (var error in failed.Errors)
            {
                var key = string.IsNullOrEmpty(prefix)
                    ? error.PropertyPath
                    : string.IsNullOrEmpty(error.PropertyPath)
                        ? prefix
                        : $"{prefix}.{error.PropertyPath}";

                modelState.AddModelError(key, error.ErrorMessage);
            }
        }
    }

    extension<TOut>(ValiMapResult<TOut> result)
    {
        public void AddToModelState(ModelStateDictionary modelState, string? prefix = null)
        {
            ArgumentNullException.ThrowIfNull(modelState);

            if (result.Value is Failed failed)
            {
                failed.AddToModelState(modelState, prefix);
            }
        }

        public bool TryGetMapped(
            [MaybeNullWhen(false)] out TOut mapped,
            ModelStateDictionary modelState,
            string? prefix = null
        )
        {
            ArgumentNullException.ThrowIfNull(modelState);

            switch (result)
            {
                case Mapped<TOut> ok:
                    mapped = ok.Value;
                    return true;

                case Failed failed:
                    failed.AddToModelState(modelState, prefix);
                    mapped = default;
                    return false;

                default:
                    mapped = default;
                    return false;
            }
        }
    }
}
