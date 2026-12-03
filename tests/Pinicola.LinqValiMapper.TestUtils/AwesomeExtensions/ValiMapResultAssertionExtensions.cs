using AwesomeAssertions.Execution;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions;

public static class ValiMapResultAssertionExtensions
{
    extension<TOut>(ValiMapResult<TOut> subject)
    {
        public ValiMapResultAssertions<TOut> Should() =>
            new(subject, AssertionChain.GetOrCreate());
    }
}
