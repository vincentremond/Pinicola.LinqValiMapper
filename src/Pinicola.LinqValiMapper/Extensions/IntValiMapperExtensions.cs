using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class IntValiMapperExtensions
{
    extension(int value)
    {
        public async ValueTask<ValiMapResult<int>> Positive() =>
            value > 0
                ? new Mapped<int>(value)
                : new Failed();
    }
}
