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

    public sealed class DateOnlyValiMapper : IValiMapper<string, DateOnly>
    {
        public ValueTask<ValiMapResult<DateOnly>> ValiMap(string source, CancellationToken cancellationToken) =>
            source.Parse<DateOnly>(CultureInfo.InvariantCulture);
    }

    public sealed class PositiveIntValiMapper : IValiMapper<int, int>
    {
        public ValueTask<ValiMapResult<int>> ValiMap(int source, CancellationToken cancellationToken) =>
            source.Positive();
    }

    public sealed class IntToNoteValiMapper : IValiMapper<int, Note>
    {
        public ValueTask<ValiMapResult<Note>> ValiMap(int source, CancellationToken cancellationToken) =>
            from n in source.Positive()
            select new Note($"#{n}");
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

    [Test]
    public async Task CrossKindAndMapperMayBeNullOverloads_HandleNullValidAndInvalidInputs()
    {
        // Arrange
        var ct = CancellationToken.None;
        var nullDto = new ContactDto();
        var validDto = new ContactDto { BirthDate = "2020-01-02", LuckyNumber = 9 };
        var invalidDto = new ContactDto { BirthDate = "nope", LuckyNumber = -2 };

        // Act: null inputs across all overloads
        var bareNullableStruct = await nullDto.LuckyNumber.MayBeNull();
        var classToStructMapperNull = await nullDto.BirthDate.MayBeNull(new DateOnlyValiMapper(), ct);
        var structToStructMapperNull = await nullDto.LuckyNumber.MayBeNull(new PositiveIntValiMapper(), ct);
        var structToClassLambdaNull = await nullDto.LuckyNumber.MayBeNull(n => from v in n.Positive() select new Note($"#{v}"));
        var structToClassMapperNull = await nullDto.LuckyNumber.MayBeNull(new IntToNoteValiMapper(), ct);

        // Act: valid inputs
        var classToStructMapperValid = await validDto.BirthDate.MayBeNull(new DateOnlyValiMapper(), ct);
        var structToStructMapperValid = await validDto.LuckyNumber.MayBeNull(new PositiveIntValiMapper(), ct);
        var structToClassLambdaValid = await validDto.LuckyNumber.MayBeNull(n => from v in n.Positive() select new Note($"#{v}"));
        var structToClassMapperValid = await validDto.LuckyNumber.MayBeNull(new IntToNoteValiMapper(), ct);

        // Act: invalid inputs
        var classToStructMapperInvalid = await invalidDto.BirthDate.MayBeNull(new DateOnlyValiMapper(), ct);
        var structToStructMapperInvalid = await invalidDto.LuckyNumber.MayBeNull(new PositiveIntValiMapper(), ct);
        var structToClassLambdaInvalid = await invalidDto.LuckyNumber.MayBeNull(n => from v in n.Positive() select new Note($"#{v}"));
        var structToClassMapperInvalid = await invalidDto.LuckyNumber.MayBeNull(new IntToNoteValiMapper(), ct);

        // Assert
        bareNullableStruct.Should().BeValid().Which.Should().BeNull();
        classToStructMapperNull.Should().BeValid().Which.Should().BeNull();
        structToStructMapperNull.Should().BeValid().Which.Should().BeNull();
        structToClassLambdaNull.Should().BeValid().Which.Should().BeNull();
        structToClassMapperNull.Should().BeValid().Which.Should().BeNull();

        classToStructMapperValid.Should().BeValid().Which.Should().Be(new DateOnly(2020, 1, 2));
        structToStructMapperValid.Should().BeValid().Which.Should().Be(9);
        structToClassLambdaValid.Should().BeValid().Which.Should().Be(new Note("#9"));
        structToClassMapperValid.Should().BeValid().Which.Should().Be(new Note("#9"));

        classToStructMapperInvalid.Should().HaveErrorFor("BirthDate", "Value is not a valid DateOnly.");
        structToStructMapperInvalid.Should().HaveErrorFor("LuckyNumber", "Value must be positive.");
        structToClassLambdaInvalid.Should().HaveErrorFor("LuckyNumber", "Value must be positive.");
        structToClassMapperInvalid.Should().HaveErrorFor("LuckyNumber", "Value must be positive.");
    }
}
