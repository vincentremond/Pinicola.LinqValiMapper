using System.Runtime.CompilerServices;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class IntValiMapperExtensions
{
    extension(int value)
    {
        public async ValueTask<ValiMapResult<int>> Positive([CallerArgumentExpression(nameof(value))] string expression = "") =>
            value > 0
                ? new Mapped<int>(value, PropertyPathHelper.FromExpression(expression))
                : new Failed(PropertyPathHelper.FromExpression(expression), "Value must be positive.");
    }
}
