using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Tests.AwersomeExtensions;

namespace Pinicola.LinqValiMapper.Tests.Extensions;

[TestFixture]
public class StringValiMapperExtensionsTests
{
    public class ProfileDto
    {
        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string? Bio { get; set; }
    }

    public record Profile(string FirstName, string LastName, string? Bio);

    [Test]
    public async Task TrimAndTrimmed_NormalizesStringsAndPreservesPropertyPath()
    {
        // Arrange
        var dto = new ProfileDto
        {
            FirstName = "  Alice  ",
            LastName = "  Smith  ",
            Bio = "  Hello world  ",
        };

        // Act
        var actual = await (
            from firstName in dto.FirstName.Trimmed().NotEmpty()
            from lastName in dto.LastName.NotNull().Trim().NotEmpty()
            from bio in dto.Bio.MayBeNull()
            select new Profile(firstName, lastName, bio)
        );

        // Assert
        actual.Should().BeValid(out var result);
        result.Should().Be(new Profile("Alice", "Smith", "  Hello world  "));
    }

    [TestCase(null, "Value cannot be null.")]
    [TestCase("   ", "Value cannot be empty.")]
    public async Task TrimmedThenNotEmpty_WhenNullOrWhitespace_ReturnsFailedWithPropertyName(
        string? invalidValue,
        string expectedMessage
    )
    {
        // Arrange
        var dto = new ProfileDto { FirstName = invalidValue!, LastName = "Smith" };

        // Act
        var actual = await (
            from firstName in dto.FirstName.Trimmed().NotEmpty()
            from lastName in dto.LastName
            select new Profile(firstName, lastName, null)
        );

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(new ValidationError("FirstName", expectedMessage));
    }

    [Test]
    public async Task BclStringTrimBeforeNotEmpty_StripsMethodCallFromPropertyPath()
    {
        // Arrange
        var dto = new ProfileDto { FirstName = "   ", LastName = "Smith" };

        // Act
        var actual = await (
            from firstName in dto.FirstName.Trim().NotEmpty()
            from lastName in dto.LastName
            select new Profile(firstName, lastName, null)
        );

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(new ValidationError("FirstName", "Value cannot be empty."));
    }

    [TestCase(null, null)]
    [TestCase("", null)]
    [TestCase("  ", "  ")]
    [TestCase("hello", "hello")]
    public async Task NullIfEmpty_NormalizesEmptyToNull(string? input, string? expected)
    {
        // Arrange
        var dto = new ProfileDto { FirstName = "Alice", LastName = "Smith", Bio = input };

        // Act
        var actual = await (
            from firstName in dto.FirstName.NotEmpty()
            from lastName in dto.LastName
            from bio in dto.Bio.NullIfEmpty()
            select new Profile(firstName, lastName, bio)
        );

        // Assert
        actual.Should().BeValid(out var result);
        result.Bio.Should().Be(expected);
    }

    [TestCase(null, null)]
    [TestCase("", null)]
    [TestCase("   ", null)]
    [TestCase("hello", "hello")]
    public async Task NullIfWhiteSpace_NormalizesWhitespaceToNull(string? input, string? expected)
    {
        // Arrange
        var dto = new ProfileDto { FirstName = "Alice", LastName = "Smith", Bio = input };

        // Act
        var actual = await (
            from firstName in dto.FirstName.NotEmpty()
            from lastName in dto.LastName
            from bio in dto.Bio.MayBeNull().NullIfWhiteSpace()
            select new Profile(firstName, lastName, bio)
        );

        // Assert
        actual.Should().BeValid(out var result);
        result.Bio.Should().Be(expected);
    }

    [Test]
    public async Task NotWhiteSpace_WhenNonWhitespace_ReturnsMapped()
    {
        // Arrange
        var dto = new ProfileDto { FirstName = "Alice", LastName = "Smith" };

        // Act
        var actual = await (
            from firstName in dto.FirstName.NotWhiteSpace()
            from lastName in dto.LastName
            select new Profile(firstName, lastName, null)
        );

        // Assert
        actual.Should().BeValid(out var result);
        result.FirstName.Should().Be("Alice");
    }

    [TestCase(null, "Value cannot be null.")]
    [TestCase("", "Value cannot be empty or whitespace.")]
    [TestCase("   \t\r\n ", "Value cannot be empty or whitespace.")]
    public async Task NotWhiteSpace_WhenNullEmptyOrWhitespace_ReturnsFailed(string? invalidValue, string expectedMessage)
    {
        // Arrange
        var dto = new ProfileDto { FirstName = invalidValue!, LastName = "Smith" };

        // Act
        var actual = await (
            from firstName in dto.FirstName.NotWhiteSpace()
            from lastName in dto.LastName
            select new Profile(firstName, lastName, null)
        );

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(new ValidationError("FirstName", expectedMessage));
    }
}
