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
}
