namespace Pinicola.LinqValiMapper;

public interface IValiMapperStrategy<in TDiscriminator, in TIn, TOut> : IValiMapper<TIn, TOut>
{
    bool CanHandle(TDiscriminator discriminator);
}
