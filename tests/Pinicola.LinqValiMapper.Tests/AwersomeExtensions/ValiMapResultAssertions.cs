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

    public AndWhichConstraint<ValiMapResultAssertions<TOut>, TOut> BeValid()
    {
        BeValid(out var result);
        return new AndWhichConstraint<ValiMapResultAssertions<TOut>, TOut>(this, result);
    }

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

    public AndWhichConstraint<ValiMapResultAssertions<TOut>, Failed> BeFailed()
    {
        BeFailed(out var failed);
        return new AndWhichConstraint<ValiMapResultAssertions<TOut>, Failed>(this, failed);
    }

    public AndConstraint<ValiMapResultAssertions<TOut>> BeFailed(out Failed failed)
    {
        switch (Subject)
        {
            case Failed f:
                failed = f;
                return new AndConstraint<ValiMapResultAssertions<TOut>>(this);
            default:
                CurrentAssertionChain
                    .FailWith("Expected {context:ValiMapResult} to be Failed, but found {0}.", Subject);
                failed = default!;
                return new AndConstraint<ValiMapResultAssertions<TOut>>(this);
        }
    }

    public AndWhichConstraint<ValiMapResultAssertions<TOut>, ValidationError> HaveErrorFor(
        string propertyPath,
        string? expectedMessage = null,
        string? expectedErrorCode = null
    )
    {
        if (Subject is not Failed failed)
        {
            CurrentAssertionChain
                .FailWith("Expected {context:ValiMapResult} to have an error for {0}, but result was Mapped {1}.", propertyPath, Subject);
            return new AndWhichConstraint<ValiMapResultAssertions<TOut>, ValidationError>(this, Array.Empty<ValidationError>());
        }

        var matching = failed.Errors
            .Where(e =>
                string.Equals(e.PropertyPath, propertyPath, StringComparison.Ordinal)
                && (expectedMessage is null || string.Equals(e.ErrorMessage, expectedMessage, StringComparison.Ordinal))
                && (expectedErrorCode is null || string.Equals(e.ErrorCode, expectedErrorCode, StringComparison.Ordinal))
            )
            .ToArray();

        if (matching.Length == 0)
        {
            CurrentAssertionChain
                .FailWith(
                    "Expected {context:ValiMapResult} to contain an error for property {0}{1}{2}, but found {3}.",
                    propertyPath,
                    expectedMessage is not null ? $" with message \"{expectedMessage}\"" : string.Empty,
                    expectedErrorCode is not null ? $" and code \"{expectedErrorCode}\"" : string.Empty,
                    failed.Errors
                );
        }

        return new AndWhichConstraint<ValiMapResultAssertions<TOut>, ValidationError>(this, matching);
    }

    public AndConstraint<ValiMapResultAssertions<TOut>> NotHaveErrorFor(string propertyPath)
    {
        if (Subject is Failed failed)
        {
            var matching = failed.Errors
                .Where(e => string.Equals(e.PropertyPath, propertyPath, StringComparison.Ordinal))
                .ToArray();

            if (matching.Length > 0)
            {
                CurrentAssertionChain
                    .FailWith("Did not expect {context:ValiMapResult} to contain errors for property {0}, but found {1}.", propertyPath, matching);
            }
        }

        return new AndConstraint<ValiMapResultAssertions<TOut>>(this);
    }
}
