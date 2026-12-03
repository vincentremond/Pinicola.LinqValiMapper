using System.Text.RegularExpressions;
using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions;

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

    [Test]
    public async Task LengthMinMaxAndExact_WhenWithinBounds_ReturnsMapped()
    {
        // Arrange
        var dto = new ProfileDto
        {
            FirstName = "Alice",
            LastName = "Smith",
            Bio = "OK",
        };

        // Act
        var actual = await (
            from firstName in dto.FirstName.MinLength(3).MaxLength(10)
            from lastName in dto.LastName.NotEmpty().Length(2, 10)
            from bio in dto.Bio.MayBeNull(b => b.HasLength(2))
            select new Profile(firstName, lastName, bio)
        );

        // Assert
        actual.Should().BeValid(out var result);
        result.Should().Be(new Profile("Alice", "Smith", "OK"));
    }

    [Test]
    public async Task LengthRules_WhenViolated_AccumulateExpectedErrors()
    {
        // Arrange
        var dto = new ProfileDto
        {
            FirstName = "Al",
            LastName = "TooLongLastNameValue",
            Bio = "ABC",
        };

        // Act
        var actual = await (
            from firstName in dto.FirstName.MinLength(3)
            from lastName in dto.LastName.MaxLength(10)
            from bio in dto.Bio.MayBeNull(b => b.NotEmpty().Length(2))
            select new Profile(firstName, lastName, bio)
        );

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("FirstName", "Value must be at least 3 characters long."),
            new ValidationError("LastName", "Value must be at most 10 characters long."),
            new ValidationError("Bio", "Value must be 2 characters long.")
        );
    }

    [Test]
    public async Task HasLengthRange_WhenOutsideBounds_ReturnsFailed()
    {
        // Arrange
        var dto = new ProfileDto { FirstName = "A", LastName = "Smith" };

        // Act
        var actual = await (
            from firstName in dto.FirstName.HasLength(2, 5)
            from lastName in dto.LastName
            select new Profile(firstName, lastName, null)
        );

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("FirstName", "Value length must be between 2 and 5 characters.")
        );
    }

    [Test]
    public async Task MatchesRegexAndPattern_ValidatesCorrectly()
    {
        // Arrange
        var alphaRegex = new Regex("^[A-Za-z]+$");
        var dtoValid = new ProfileDto { FirstName = "Alice", LastName = "smith" };
        var dtoInvalid = new ProfileDto { FirstName = "Alice123", LastName = "123" };

        // Act
        var validResult = await (
            from firstName in dtoValid.FirstName.Matches(alphaRegex)
            from lastName in dtoValid.LastName.Matches("^[a-z]+$", RegexOptions.IgnoreCase)
            select new Profile(firstName, lastName, null)
        );

        var invalidResult = await (
            from firstName in dtoInvalid.FirstName.Matches(alphaRegex)
            from lastName in dtoInvalid.LastName.Matches("^[a-z]+$")
            select new Profile(firstName, lastName, null)
        );

        // Assert
        validResult.Should().BeValid(out var mapped);
        mapped.Should().Be(new Profile("Alice", "smith", null));

        invalidResult.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("FirstName", "Value must match pattern '^[A-Za-z]+$'."),
            new ValidationError("LastName", "Value must match pattern '^[a-z]+$'.")
        );
    }

    [TestCase("alice@example.com", true)]
    [TestCase("user.name+tag@sub.domain.org", true)]
    [TestCase("", false)]
    [TestCase("plainaddress", false)]
    [TestCase("@missinglocal.com", false)]
    [TestCase("missingdomain@", false)]
    [TestCase("two@@signs.com", false)]
    public async Task EmailAddress_ValidatesFormat(string email, bool expectedValid)
    {
        // Arrange
        var dto = new ProfileDto { FirstName = email, LastName = "Smith" };

        // Act
        var actual = await (
            from firstName in dto.FirstName.EmailAddress()
            from lastName in dto.LastName
            select new Profile(firstName, lastName, null)
        );

        // Assert
        if (expectedValid)
        {
            actual.Should().BeValid(out var result);
            result.FirstName.Should().Be(email);
        }
        else
        {
            actual.Should().BeFailed(out var failed);
            failed.Errors.Should().Equal(new ValidationError("FirstName", "Value is not a valid email address."));
        }
    }

    [Test]
    public async Task StartsWithEndsWithAndContains_ValidateSubstrings()
    {
        // Arrange
        var validDto = new ProfileDto { FirstName = "PRE-mid-SUF", LastName = "hello-world" };
        var invalidDto = new ProfileDto { FirstName = "wrong", LastName = "nope" };

        // Act
        var validResult = await (
            from firstName in validDto.FirstName.MustStartWith("PRE-").EndsWith("-SUF").Contains("-mid-")
            from lastName in validDto.LastName.NotEmpty().StartsWith("HELLO-", StringComparison.OrdinalIgnoreCase).Contains("WORLD", StringComparison.OrdinalIgnoreCase)
            select new Profile(firstName, lastName, null)
        );

        var invalidResult = await (
            from firstName in invalidDto.FirstName.MustStartWith("PRE-")
            from lastName in invalidDto.LastName.MustEndWith("-SUF")
            from bio in "abc".NotEmpty().Contains("xyz")
            select new Profile(firstName, lastName, bio)
        );

        // Assert
        validResult.Should().BeValid(out _);

        invalidResult.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("FirstName", "Value must start with 'PRE-'."),
            new ValidationError("LastName", "Value must end with '-SUF'."),
            new ValidationError("", "Value must contain 'xyz'.")
        );
    }

    [Test]
    public async Task ChainedStringAliasExtensions_ValidateAndNormalize()
    {
        // Arrange
        var dto = new ProfileDto { FirstName = "  PRE-mid-SUF  ", LastName = "hello", Bio = "" };

        // Act
        var actual = await (
            from firstName in dto.FirstName.NotNull().Trimmed().HasLength(11).HasLength(5, 20).MustStartWith("PRE-").MustEndWith("-SUF").MustContain("-mid-")
            from lastName in dto.LastName.MustContain("ell")
            from bio in dto.Bio.MayBeNull().NullIfEmpty()
            select new Profile(firstName, lastName, bio)
        );

        // Assert
        actual.Should().BeValid().Which.Should().Be(new Profile("PRE-mid-SUF", "hello", null));
    }
}
