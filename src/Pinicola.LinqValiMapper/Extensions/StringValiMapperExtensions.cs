using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class StringValiMapperExtensions
{
    extension(ValiMapResult<string> value)
    {
        public ValiMapResult<string> NotEmpty() =>
            value switch
            {
                Mapped<string> { Value.Length: > 0 } mapped => mapped,
                Mapped<string> => new Failed(),
                Failed failed => failed,
            };
    }
}
