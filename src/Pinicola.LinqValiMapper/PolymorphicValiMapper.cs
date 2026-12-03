using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper;

public class PolymorphicValiMapper<TBaseIn, TBaseOut> : IValiMapper<TBaseIn, TBaseOut>
    where TBaseIn : class
{
    private readonly List<Func<TBaseIn, CancellationToken, ValueTask<ValiMapResult<TBaseOut>>?>> _branches = [];

    public PolymorphicValiMapper<TBaseIn, TBaseOut> Add<TDerivedIn, TDerivedOut>(
        IValiMapper<TDerivedIn, TDerivedOut> mapper
    )
        where TDerivedIn : class, TBaseIn
        where TDerivedOut : TBaseOut =>
        Add<TDerivedIn, TDerivedOut>(mapper.ValiMap, static x => x);

    public PolymorphicValiMapper<TBaseIn, TBaseOut> Add<TDerivedIn, TDerivedOut>(
        Func<TDerivedIn, ValueTask<ValiMapResult<TDerivedOut>>> mapper
    )
        where TDerivedIn : class, TBaseIn
        where TDerivedOut : TBaseOut =>
        Add<TDerivedIn, TDerivedOut>((x, _) => mapper(x), static x => x);

    public PolymorphicValiMapper<TBaseIn, TBaseOut> Add<TDerivedIn, TDerivedOut>(
        Func<TDerivedIn, CancellationToken, ValueTask<ValiMapResult<TDerivedOut>>> mapper
    )
        where TDerivedIn : class, TBaseIn
        where TDerivedOut : TBaseOut =>
        Add<TDerivedIn, TDerivedOut>(mapper, static x => x);

    public PolymorphicValiMapper<TBaseIn, TBaseOut> Add<TDerivedIn, TDerivedOut>(
        IValiMapper<TDerivedIn, TDerivedOut> mapper,
        Func<TDerivedOut, TBaseOut> projectToBase
    )
        where TDerivedIn : class, TBaseIn =>
        Add<TDerivedIn, TDerivedOut>(mapper.ValiMap, projectToBase);

    public PolymorphicValiMapper<TBaseIn, TBaseOut> Add<TDerivedIn, TDerivedOut>(
        Func<TDerivedIn, ValueTask<ValiMapResult<TDerivedOut>>> mapper,
        Func<TDerivedOut, TBaseOut> projectToBase
    )
        where TDerivedIn : class, TBaseIn =>
        Add<TDerivedIn, TDerivedOut>((x, _) => mapper(x), projectToBase);

    public PolymorphicValiMapper<TBaseIn, TBaseOut> Add<TDerivedIn, TDerivedOut>(
        Func<TDerivedIn, CancellationToken, ValueTask<ValiMapResult<TDerivedOut>>> mapper,
        Func<TDerivedOut, TBaseOut> projectToBase
    )
        where TDerivedIn : class, TBaseIn
    {
        _branches.Add((source, ct) => source is TDerivedIn derived
            ? MapDerived(derived, mapper, projectToBase, ct)
            : null);
        return this;
    }

    public async ValueTask<ValiMapResult<TBaseOut>> ValiMap(TBaseIn source, CancellationToken cancellationToken)
    {
        if (source is null)
        {
            return new Failed(string.Empty, "Value cannot be null.");
        }

        foreach (var branch in _branches)
        {
            var matchedTask = branch(source, cancellationToken);
            if (matchedTask.HasValue)
            {
                return await matchedTask.Value;
            }
        }

        return new Failed(string.Empty, $"Unsupported subtype '{source.GetType().Name}'.");
    }

    private static async ValueTask<ValiMapResult<TBaseOut>> MapDerived<TDerivedIn, TDerivedOut>(
        TDerivedIn derived,
        Func<TDerivedIn, CancellationToken, ValueTask<ValiMapResult<TDerivedOut>>> mapper,
        Func<TDerivedOut, TBaseOut> projectToBase,
        CancellationToken cancellationToken
    ) =>
        await mapper(derived, cancellationToken) switch
        {
            Mapped<TDerivedOut> mapped => new Mapped<TBaseOut>(projectToBase(mapped.Value), mapped.PropertyPath),
            Failed failed => failed,
        };
}
