using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class ObjectValiMapperExtensions
{
    extension<T>(T? value) where T : class
    {
        public ValiMapResult<T> NotNull() =>
            value is not null
                ? new Mapped<T>(value)
                : new Failed();
    }

    extension<TSource>(ValiMapResult<TSource> source)
    {
        public ValiMapResult<TResult> ValiMap<TResult>(Func<TSource, ValiMapResult<TResult>> mapper) =>
            source switch
            {
                Mapped<TSource> mapped => mapper(mapped.Value),
                Failed failed => failed,
            };
    }
}
