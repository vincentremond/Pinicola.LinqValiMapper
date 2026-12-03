using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions;

namespace Pinicola.LinqValiMapper.Tests.Extensions;

[TestFixture]
public class ErrorAndLinqWhereTests
{
    [Test]
    public void ToDictionary_GroupsMultipleMessagesByPropertyPath()
    {
        // Arrange
        var failed = new Failed([
            new ValidationError("FirstName", "Value cannot be empty."),
            new ValidationError("Address.ZipCode", "Invalid zip code."),
            new ValidationError("Address.ZipCode", "Zip code is blocked."),
        ]);

        // Act
        var dictionary = failed.ToDictionary();

        // Assert
        dictionary.Should().HaveCount(2);
        dictionary["FirstName"].Should().Equal("Value cannot be empty.");
        dictionary["Address.ZipCode"].Should().Equal("Invalid zip code.", "Zip code is blocked.");
    }

    [Test]
    public void ValidationError_SupportsOptionalErrorCodeAndPreservesAcrossPrefix()
    {
        // Arrange
        var inner = new Failed("ZipCode", "Invalid zip code.", "ZIP_INVALID");

        // Act
        var outer = new ValidationError("FirstName", "Required.");
        var prefixed = inner.ToDictionary();

        // Assert
        outer.ErrorCode.Should().BeNull();
        inner.Errors.Should().Equal(new ValidationError("ZipCode", "Invalid zip code.", "ZIP_INVALID"));
        prefixed["ZipCode"].Should().Equal("Invalid zip code.");
    }

    public class AccountDto
    {
        public string Username { get; set; } = null!;
        public int Age { get; set; }
    }

    [TestCase("", "Username is required.", "USERNAME_REQUIRED")]
    [TestCase("ab", "Username must have 3+ chars.", "USERNAME_MIN_LENGTH")]
    public async Task WithMessageAndWithCode_OnlyOverridePrecedingFailedStep(
        string invalidUsername,
        string expectedMessage,
        string expectedCode
    )
    {
        // Arrange
        var dto = new AccountDto { Username = invalidUsername, Age = 12 };

        // Act
        var actual = await (
            from username in dto.Username
                .NotEmpty().WithMessage("Username is required.").WithCode("USERNAME_REQUIRED")
                .MinLength(3).WithMessage("Username must have 3+ chars.").WithCode("USERNAME_MIN_LENGTH")
            from age in dto.Age
                .GreaterThanOrEqualTo(18).WithMessage("Must be an adult.").WithCode("AGE_ADULT")
            select (username, age)
        );

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Username", expectedMessage, expectedCode),
            new ValidationError("Age", "Must be an adult.", "AGE_ADULT")
        );
    }

    public class BookingDto
    {
        public string Title { get; set; } = null!;
        public string StartDate { get; set; } = null!;
        public string EndDate { get; set; } = null!;
    }

    public record Booking(string Title, DateOnly StartDate, DateOnly EndDate);

    [Test]
    public async Task LinqWhere_ValidatesCrossPropertyConstraintAndContinuesAccumulating()
    {
        // Arrange
        var validDto = new BookingDto { Title = "Trip", StartDate = "2026-06-01", EndDate = "2026-06-10" };
        var invalidDto = new BookingDto { Title = "", StartDate = "2026-06-10", EndDate = "2026-06-01" };

        // Act
        var validResult = await (
            from startDate in validDto.StartDate.Parse<DateOnly>(System.Globalization.CultureInfo.InvariantCulture)
            from endDate in validDto.EndDate.Parse<DateOnly>(System.Globalization.CultureInfo.InvariantCulture)
            where startDate <= endDate
            from title in validDto.Title.NotEmpty()
            select new Booking(title, startDate, endDate)
        );

        var invalidResult = await (
            from startDate in invalidDto.StartDate.Parse<DateOnly>(System.Globalization.CultureInfo.InvariantCulture)
            from endDate in invalidDto.EndDate.Parse<DateOnly>(System.Globalization.CultureInfo.InvariantCulture)
            where startDate <= endDate
            from title in invalidDto.Title.NotEmpty()
            select new Booking(title, startDate, endDate)
        );

        // Assert
        validResult.Should().BeValid(out var booking);
        booking.Should().Be(new Booking("Trip", new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 10)));

        invalidResult.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("", "The specified condition was not met."),
            new ValidationError("Title", "Value cannot be empty.")
        );
    }
}
