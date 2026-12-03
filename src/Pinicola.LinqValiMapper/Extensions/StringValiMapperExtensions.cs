using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class StringValiMapperExtensions
{
    extension(string? value)
    {
        public ValiMapResult<string> NotNull() =>
            value is not null
                ? new Mapped<string>(value)
                : new Failed();
    }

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
