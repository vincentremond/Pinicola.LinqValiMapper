using System.Globalization;
using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions;

namespace Pinicola.LinqValiMapper.Tests.Extensions;

[TestFixture]
public class MayBeNullValiMapperExtensionsTests
{
    public class ContactDto
    {
        public string? Nickname { get; set; }
        public string? BirthDate { get; set; }
        public int? LuckyNumber { get; set; }
        public NoteDto? Note { get; set; }
    }

    public class NoteDto
    {
        public string Text { get; set; } = null!;
    }

    public record Note(string Text);

    public record Contact(string? Nickname, DateOnly? BirthDate, int? LuckyNumber, Note? Note);

    public sealed class NoteValiMapper : IValiMapper<NoteDto, Note>
    {
        public ValueTask<ValiMapResult<Note>> ValiMap(NoteDto source, CancellationToken cancellationToken) =>
            from text in source.Text.Trimmed().NotEmpty()
            select new Note(text);
    }

    private static ValueTask<ValiMapResult<Contact>> MapContact(ContactDto dto, CancellationToken ct) =>
        from nickname in dto.Nickname.MayBeNull(n => n.Trimmed().NotEmpty())
        from birthDate in dto.BirthDate.MayBeNull(b => b.Parse<DateOnly>(CultureInfo.InvariantCulture))
        from luckyNumber in dto.LuckyNumber.MayBeNull(l => l.Positive())
        from note in dto.Note.MayBeNull(new NoteValiMapper(), ct)
        select new Contact(nickname, birthDate, luckyNumber, note);

    [Test]
    public async Task AllNullOptionalFields_ReturnsMappedWithNulls()
    {
        // Arrange
        var dto = new ContactDto();

        // Act
        var actual = await MapContact(dto, CancellationToken.None);

        // Assert
        actual.Should().BeValid(out var result);
        result.Should().Be(new Contact(null, null, null, null));
    }

    [Test]
    public async Task AllNonNullValidOptionalFields_ReturnsMappedValues()
    {
        // Arrange
        var dto = new ContactDto
        {
            Nickname = "  Bob  ",
            BirthDate = "2000-05-10",
            LuckyNumber = 7,
            Note = new NoteDto { Text = "  VIP  " },
        };

        // Act
        var actual = await MapContact(dto, CancellationToken.None);

        // Assert
        actual.Should().BeValid(out var result);
        result.Should().Be(new Contact("Bob", new DateOnly(2000, 5, 10), 7, new Note("VIP")));
    }

    [Test]
    public async Task NonNullInvalidOptionalFields_AccumulatesPrefixedErrors()
    {
        // Arrange
        var dto = new ContactDto
        {
            Nickname = "   ",
            BirthDate = "invalid-date",
            LuckyNumber = 0,
            Note = new NoteDto { Text = "" },
        };

        // Act
        var actual = await MapContact(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("Nickname", "Value cannot be empty."),
            new ValidationError("BirthDate", "Value is not a valid DateOnly."),
            new ValidationError("LuckyNumber", "Value must be positive."),
            new ValidationError("Note.Text", "Value cannot be empty.")
        );
    }
}
