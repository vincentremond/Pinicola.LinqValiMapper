using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions;

namespace Pinicola.LinqValiMapper.Tests.Extensions;

[TestFixture]
public class ObjectValiMapperExtensionsTests
{
    public class ParentDto
    {
        public string? Code { get; set; }
        public int? Count { get; set; }
        public ChildDto? Child { get; set; }
    }

    public class ChildDto
    {
        public LeafDto? Leaf { get; set; }
    }

    public class LeafDto
    {
        public string Name { get; set; } = null!;
    }

    public record Leaf(string Name);
    public record Child(Leaf Leaf);

    public sealed class LeafValiMapper : IValiMapper<LeafDto, Leaf>
    {
        public ValueTask<ValiMapResult<Leaf>> ValiMap(LeafDto source, CancellationToken cancellationToken) =>
            from name in source.Name.NotEmpty()
            select new Leaf(name);
    }

    private sealed class ExactCodeStrategy : IValiMapperStrategy<string, string, Leaf>
    {
        public bool CanHandle(string discriminator) => discriminator == "DEFAULT";

        public ValueTask<ValiMapResult<Leaf>> ValiMap(string source, CancellationToken cancellationToken) =>
            from s in source.NotEmpty()
            select new Leaf(s);
    }

    [Test]
    public async Task NotNull_ForReferenceAndNullableStruct_UnwrapsOrFailsWithPropertyPath()
    {
        // Arrange
        var validDto = new ParentDto { Code = "ABC", Count = 5 };
        var nullDto = new ParentDto { Code = null, Count = null };

        // Act
        var validResult = await (
            from code in validDto.Code.NotNull()
            from count in validDto.Count.NotNull()
            select (code, count)
        );

        var nullResult = await (
            from code in nullDto.Code.NotNull()
            from count in nullDto.Count.NotNull()
            select (code, count)
        );

        // Assert
        validResult.Should().BeValid().Which.Should().Be(("ABC", 5));
        nullResult.Should()
            .HaveErrorFor("Code", "Value cannot be null.")
            .And.HaveErrorFor("Count", "Value cannot be null.");
    }

    [Test]
    public async Task Must_SupportsSyncTaskAndValueTaskPredicatesWithAndWithoutCancellationToken()
    {
        // Arrange
        var dto = new ParentDto { Code = "VALID" };
        using var cts = new CancellationTokenSource();

        // Act
        var validResult = await dto.Code
            .Must(static s => s.Length == 5)
            .Must(static s => Task.FromResult(s.StartsWith('V')))
            .Must(static async s =>
            {
                await Task.CompletedTask;
                return s.EndsWith('D');
            })
            .Must(static (s, ct) =>
            {
                ct.ThrowIfCancellationRequested();
                return Task.FromResult(s == "VALID");
            }, cts.Token)
            .Must(static async (s, ct) =>
            {
                ct.ThrowIfCancellationRequested();
                await Task.CompletedTask;
                return s.Length > 0;
            }, cts.Token);

        var directTaskMust = await dto.Code.Must(static s => Task.FromResult(s == "VALID"));
        var directValueTaskMust = await dto.Code.Must(static s => ValueTask.FromResult(s == "VALID"));
        var directTaskCtMust = await dto.Code.Must(static (s, _) => Task.FromResult(s == "VALID"), cts.Token);
        var failedResult = await dto.Code.Must(static (_, _) => ValueTask.FromResult(false), cts.Token, "Async check failed.");
        var shortCircuitedAsyncMusts = await ((string?)null)
            .NotNull()
            .Must(static _ => Task.FromResult(true))
            .Must(static _ => ValueTask.FromResult(true))
            .Must(static (_, _) => Task.FromResult(true), cts.Token)
            .Must(static (_, _) => ValueTask.FromResult(true), cts.Token);

        // Assert
        validResult.Should().BeValid().Which.Should().Be("VALID");
        directTaskMust.Should().BeValid();
        directValueTaskMust.Should().BeValid();
        directTaskCtMust.Should().BeValid();
        failedResult.Should().HaveErrorFor("Code", "Async check failed.");
        shortCircuitedAsyncMusts.Should().BeFailed();
    }

    [Test]
    public async Task ValiMap_PrefixesMultiLevelNestedPathsAndShortCircuitsWhenParentNull()
    {
        // Arrange
        var leafMapper = new LeafValiMapper();
        var resolver = new ValiMapperStrategyResolver<string, string, Leaf>([new ExactCodeStrategy()]);
        var validDto = new ParentDto
        {
            Code = "OK",
            Child = new ChildDto { Leaf = new LeafDto { Name = "Pine" } },
        };
        var invalidLeafDto = new ParentDto
        {
            Code = "",
            Child = new ChildDto { Leaf = new LeafDto { Name = "" } },
        };
        var nullChildDto = new ParentDto { Child = null };

        // Act
        var validSimpleDelegate = await validDto.Child.ValiMap(child =>
            from leaf in child.Leaf.NotNull().ValiMap(l => from n in l.Name.NotEmpty() select new Leaf(n))
            select new Child(leaf)
        );

        var deepFailure = await invalidLeafDto.Child.ValiMap(
            (child, ct) => from leaf in child.Leaf.ValiMap(leafMapper, ct) select new Child(leaf),
            CancellationToken.None
        );

        var nullParentFailure = await nullChildDto.Child
            .NotNull()
            .ValiMap(child => from leaf in child.Leaf.ValiMap(leafMapper, CancellationToken.None) select new Child(leaf));

        var shortCircuitedStrategy = await invalidLeafDto.Code
            .NotEmpty()
            .ValiMap(resolver, "DEFAULT", CancellationToken.None);

        // Assert
        validSimpleDelegate.Should().BeValid().Which.Should().Be(new Child(new Leaf("Pine")));
        deepFailure.Should().HaveErrorFor("Child.Leaf.Name", "Value cannot be empty.");
        nullParentFailure.Should().HaveErrorFor("Child", "Value cannot be null.");
        shortCircuitedStrategy.Should().HaveErrorFor("Code", "Value cannot be empty.");
    }

    [Test]
    public async Task ReferenceNotEqualAndFailedValueEquality_BehaveExpectedly()
    {
        // Arrange
        var dto = new ParentDto { Code = "FORBIDDEN" };
        var f1 = new Failed("Code", "Bad");
        var f2 = new Failed("Code", "Bad");

        // Act
        var notEqualFailure = await dto.Code.NotEqual("FORBIDDEN");

        // Assert
        notEqualFailure.Should().HaveErrorFor("Code", "Value must not equal 'FORBIDDEN'.");
        f1.Should().Be(f2);
        f1.GetHashCode().Should().Be(f2.GetHashCode());
    }
}
