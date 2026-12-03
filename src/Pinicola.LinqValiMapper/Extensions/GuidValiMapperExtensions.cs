using System.Runtime.CompilerServices;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class GuidValiMapperExtensions
{
    extension(Guid value)
    {
        public async ValueTask<ValiMapResult<Guid>> NotEmpty(
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            value != Guid.Empty
                ? new Mapped<Guid>(value, PropertyPathHelper.FromExpression(expression))
                : new Failed(PropertyPathHelper.FromExpression(expression), "Value cannot be empty.");
    }

    extension(Guid? value)
    {
        public async ValueTask<ValiMapResult<Guid>> NotEmpty(
            [CallerArgumentExpression(nameof(value))] string expression = ""
        ) =>
            await value.NotNull(expression).NotEmpty();
    }

    extension(ValueTask<ValiMapResult<Guid>> value)
    {
        public async ValueTask<ValiMapResult<Guid>> NotEmpty() =>
            await value.Must(static g => g != Guid.Empty, "Value cannot be empty.");
    }
}
