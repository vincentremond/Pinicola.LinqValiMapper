using AwesomeAssertions;
using AwesomeAssertions.Execution;
using AwesomeAssertions.Primitives;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Tests.AwersomeExtensions;

public static class ValiMapResultAssertionExtensions
{
    extension<TOut>(ValiMapResult<TOut> subject)
    {
        public ValiMapResultAssertions<TOut> Should() =>
            new(subject, AssertionChain.GetOrCreate());
    }
}

public class ValiMapResultAssertions<TOut> : ReferenceTypeAssertions<ValiMapResult<TOut>, ValiMapResultAssertions<TOut>>
{
    public ValiMapResultAssertions(ValiMapResult<TOut> subject, AssertionChain assertionChain) : base(subject, assertionChain)
    {
    }

    protected override string Identifier { get; } = "ValiMapResult";

    public AndConstraint<ValiMapResultAssertions<TOut>> BeValid(out TOut result)
    {
        switch (Subject)
        {
            case Mapped<TOut> mapped:
                result = mapped.Value;
                return new AndConstraint<ValiMapResultAssertions<TOut>>(this);
            default:
                CurrentAssertionChain
                    .FailWith("Expected {context:ValiMapResult} to be Mapped, but found {0}.", Subject);
                result = default!;
                return new AndConstraint<ValiMapResultAssertions<TOut>>(this);
        }
    }

    public AndConstraint<ValiMapResultAssertions<TOut>> BeFailed()
    {
        if (Subject is not Failed)
        {
            CurrentAssertionChain
                .FailWith("Expected {context:ValiMapResult} to be Failed, but found {0}.", Subject);
        }

        return new AndConstraint<ValiMapResultAssertions<TOut>>(this);
    }
}
