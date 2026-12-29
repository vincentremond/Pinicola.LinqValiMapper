using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions;

namespace Pinicola.LinqValiMapper.Tests.Extensions;

[TestFixture]
public class ValiMapResultLinqExtensionsTests
{
    public class FormDto
    {
        public string First { get; set; } = null!;
        public string Second { get; set; } = null!;
        public int? Count { get; set; }
        public BoxDto Box { get; set; } = null!;
    }

    public class BoxDto
    {
        public string Label { get; set; } = null!;
    }

    [Test]
    public async Task BareReferenceAndNullableStructInFromClauses_ImplicitlyValidateNotNull()
    {
        // Arrange
        var validDto = new FormDto
        {
            First = "A",
            Second = "B",
            Count = 10,
            Box = new BoxDto { Label = "OK" },
        };

        var invalidDto = new FormDto
        {
            First = null!,
            Second = null!,
            Count = null,
            Box = null!,
        };

        // Act
        var validResult = await (
            from first in validDto.First
            from box in validDto.Box
            from second in validDto.Second
            from count in validDto.Count
            select (first, box.Label, second, count)
        );

        var invalidResult = await (
            from first in invalidDto.First
            from box in invalidDto.Box
            from second in invalidDto.Second
            from count in invalidDto.Count
            select (first, box.Label, second, count)
        );

        // Assert
        validResult.Should().BeValid().Which.Should().Be(("A", "OK", "B", 10));
        invalidResult.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("First", "Value cannot be null."),
            new ValidationError("Box", "Value cannot be null."),
            new ValidationError("Second", "Value cannot be null."),
            new ValidationError("Count", "Value cannot be null.")
        );
    }

    [Test]
    public async Task Select_SingleBarePropertyClause_ImplicitlyValidatesNotNull()
    {
        // Arrange
        var validBox = new FormDto { Box = new BoxDto { Label = "X" } };
        var nullBox = new FormDto { Box = null! };

        // Act
        var validResult = await (from box in validBox.Box select box.Label);
        var nullResult = await (from box in nullBox.Box select box.Label);

        // Assert
        validResult.Should().BeValid().Which.Should().Be("X");
        nullResult.Should().HaveErrorFor("Box", "Value cannot be null.");
    }

    [Test]
    public async Task SelectMany_DependentClause_ExecutesWhenPrerequisiteValidEvenIfEarlierClauseFailed()
    {
        // Arrange
        var dtoWithValidPrefix = new FormDto { First = "", Second = "PRE-", Count = 5 };
        var dtoWithInvalidPrefix = new FormDto { First = "", Second = "", Count = 5 };

        // Act
        var resultWhenDepValid = await (
            from first in dtoWithValidPrefix.First.NotEmpty()
            from prefix in dtoWithValidPrefix.Second.NotEmpty()
            from combined in "wrong-value".NotEmpty().StartsWith(prefix)
            select (first, combined)
        );

        var resultWhenDepInvalid = await (
            from first in dtoWithInvalidPrefix.First.NotEmpty()
            from prefix in dtoWithInvalidPrefix.Second.NotEmpty()
            from combined in "wrong-value".NotEmpty().StartsWith(prefix)
            select (first, combined)
        );

        // Assert
        resultWhenDepValid.Should().BeFailed(out var failed1);
        failed1.Errors.Should().Equal(
            new ValidationError("First", "Value cannot be empty."),
            new ValidationError("", "Value must start with 'PRE-'.")
        );

        resultWhenDepInvalid.Should().BeFailed(out var failed2);
        failed2.Errors.Should().Equal(
            new ValidationError("First", "Value cannot be empty."),
            new ValidationError("Second", "Value cannot be empty.")
        );
    }

    [Test]
    public async Task BareStringAndClassWhereSelectAndSelectManyOverloads_ValidateCorrectly()
    {
        // Arrange
        var dto = new FormDto
        {
            First = "Alpha",
            Second = "Beta",
            Box = new BoxDto { Label = "Tag" },
        };

        // Act
        var bareStrSelect = await (from s in dto.First select s.ToUpperInvariant());
        var bareStrWhere = await (from s in dto.First where s.Length == 5 select s);
        var bareStrSelectMany = await (from s in dto.First from n in s.NotEmpty() select n);
        var bareClassWhere = await (from b in dto.Box where b.Label == "Tag" select b.Label);
        var bareClassSelectMany = await (from b in dto.Box from l in b.Label select l);
        var bareClassSelectManyResult = await (from b in dto.Box from l in b.Label.NotEmpty() select l);

        // Assert
        bareStrSelect.Should().BeValid().Which.Should().Be("ALPHA");
        bareStrWhere.Should().BeValid().Which.Should().Be("Alpha");
        bareStrSelectMany.Should().BeValid().Which.Should().Be("Alpha");
        bareClassWhere.Should().BeValid().Which.Should().Be("Tag");
        bareClassSelectMany.Should().BeValid().Which.Should().Be("Tag");
        bareClassSelectManyResult.Should().BeValid().Which.Should().Be("Tag");
    }

    [Test]
    public async Task SelectMany_WhenEarlierClauseFailsAndLaterClausesSucceed_DoesNotExecuteSelectProjection()
    {
        // Arrange
        var projectionExecuted = false;
        var invalidFirst = new[] { Guid.Empty };
        var validSecond = new[] { Guid.NewGuid() };
        var validThird = new[] { Guid.NewGuid() };

        // Act
        var actual = await (
            from first in invalidFirst.ValiMapEach(id => id.NotEmpty())
            from second in validSecond.ValiMapEach(id => id.NotEmpty())
            from third in validThird.ValiMapEach(id => id.NotEmpty())
            select CreateResult(first, second, third)
        );

        // Assert
        projectionExecuted.Should().BeFalse();
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(new ValidationError("[0]", "Value cannot be empty."));

        object CreateResult(
            System.Collections.Immutable.ImmutableList<Guid> first,
            System.Collections.Immutable.ImmutableList<Guid> second,
            System.Collections.Immutable.ImmutableList<Guid> third
        )
        {
            projectionExecuted = true;
            ArgumentNullException.ThrowIfNull(first);
            return new { first, second, third };
        }
    }
}
