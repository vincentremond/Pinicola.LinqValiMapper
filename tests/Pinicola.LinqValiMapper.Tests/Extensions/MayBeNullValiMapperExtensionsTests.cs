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

    public readonly record struct OptionalValue<T>(bool HasValue, T? Value)
    {
        public static OptionalValue<T> None => new(false, default);
        public static OptionalValue<T> Some(T value) => new(true, value);
    }

    [Test]
    public async Task DefaultIfNull_ClassAndStruct_ReturnsFallbackWhenNullPreservesValidAndPropagatesFailure()
    {
        // Arrange
        var nullDto = new ContactDto();
        var validDto = new ContactDto { Nickname = "  Ada  ", LuckyNumber = 42 };
        var invalidDto = new ContactDto { Nickname = "   ", LuckyNumber = -5 };

        // Act
        var nullClassVal = await nullDto.Nickname.MayBeNull(n => n.Trimmed().NotEmpty()).DefaultIfNull("anon");
        var nullClassFactory = await nullDto.Nickname.MayBeNull(n => n.Trimmed().NotEmpty()).DefaultIfNull(() => "lazy");
        var validClassVal = await validDto.Nickname.MayBeNull(n => n.Trimmed().NotEmpty()).DefaultIfNull("anon");
        var validClassFactory = await validDto.Nickname.MayBeNull(n => n.Trimmed().NotEmpty()).DefaultIfNull(() => "lazy");
        var invalidClassVal = await invalidDto.Nickname.MayBeNull(n => n.Trimmed().NotEmpty()).DefaultIfNull("anon");
        var invalidClassFactory = await invalidDto.Nickname.MayBeNull(n => n.Trimmed().NotEmpty()).DefaultIfNull(() => "lazy");

        var nullStructVal = await nullDto.LuckyNumber.MayBeNull(l => l.Positive()).DefaultIfNull(7);
        var nullStructFactory = await nullDto.LuckyNumber.MayBeNull(l => l.Positive()).DefaultIfNull(() => 9);
        var validStructVal = await validDto.LuckyNumber.MayBeNull(l => l.Positive()).DefaultIfNull(7);
        var validStructFactory = await validDto.LuckyNumber.MayBeNull(l => l.Positive()).DefaultIfNull(() => 9);
        var invalidStructVal = await invalidDto.LuckyNumber.MayBeNull(l => l.Positive()).DefaultIfNull(7);
        var invalidStructFactory = await invalidDto.LuckyNumber.MayBeNull(l => l.Positive()).DefaultIfNull(() => 9);

        // Assert
        nullClassVal.Should().BeValid().Which.Should().Be("anon");
        nullClassFactory.Should().BeValid().Which.Should().Be("lazy");
        validClassVal.Should().BeValid().Which.Should().Be("Ada");
        validClassFactory.Should().BeValid().Which.Should().Be("Ada");
        invalidClassVal.Should().HaveErrorFor("Nickname", "Value cannot be empty.");
        invalidClassFactory.Should().HaveErrorFor("Nickname", "Value cannot be empty.");

        nullStructVal.Should().BeValid().Which.Should().Be(7);
        nullStructFactory.Should().BeValid().Which.Should().Be(9);
        validStructVal.Should().BeValid().Which.Should().Be(42);
        validStructFactory.Should().BeValid().Which.Should().Be(42);
        invalidStructVal.Should().HaveErrorFor("LuckyNumber", "Value must be positive.");
        invalidStructFactory.Should().HaveErrorFor("LuckyNumber", "Value must be positive.");
    }

    [Test]
    public async Task Match_ClassAndStruct_ProjectsNonNullNullAndPropagatesFailure()
    {
        // Arrange
        var ct = CancellationToken.None;
        var nullDto = new ContactDto();
        var validDto = new ContactDto { Note = new NoteDto { Text = "  Hi  " }, LuckyNumber = 5 };
        var invalidDto = new ContactDto { Note = new NoteDto { Text = "" }, LuckyNumber = 0 };

        // Act
        var nullClassVal = await nullDto.Note.MayBeNull(new NoteValiMapper(), ct).Match(OptionalValue<Note>.Some, OptionalValue<Note>.None);
        var nullClassFactory = await nullDto.Note.MayBeNull(new NoteValiMapper(), ct).Match(OptionalValue<Note>.Some, () => OptionalValue<Note>.None);
        var validClassVal = await validDto.Note.MayBeNull(new NoteValiMapper(), ct).Match(OptionalValue<Note>.Some, OptionalValue<Note>.None);
        var validClassFactory = await validDto.Note.MayBeNull(new NoteValiMapper(), ct).Match(OptionalValue<Note>.Some, () => OptionalValue<Note>.None);
        var invalidClassVal = await invalidDto.Note.MayBeNull(new NoteValiMapper(), ct).Match(OptionalValue<Note>.Some, OptionalValue<Note>.None);
        var invalidClassFactory = await invalidDto.Note.MayBeNull(new NoteValiMapper(), ct).Match(OptionalValue<Note>.Some, () => OptionalValue<Note>.None);

        var nullStructVal = await nullDto.LuckyNumber.MayBeNull(l => l.Positive()).Match(OptionalValue<int>.Some, OptionalValue<int>.None);
        var nullStructFactory = await nullDto.LuckyNumber.MayBeNull(l => l.Positive()).Match(OptionalValue<int>.Some, () => OptionalValue<int>.None);
        var validStructVal = await validDto.LuckyNumber.MayBeNull(l => l.Positive()).Match(OptionalValue<int>.Some, OptionalValue<int>.None);
        var validStructFactory = await validDto.LuckyNumber.MayBeNull(l => l.Positive()).Match(OptionalValue<int>.Some, () => OptionalValue<int>.None);
        var invalidStructVal = await invalidDto.LuckyNumber.MayBeNull(l => l.Positive()).Match(OptionalValue<int>.Some, OptionalValue<int>.None);
        var invalidStructFactory = await invalidDto.LuckyNumber.MayBeNull(l => l.Positive()).Match(OptionalValue<int>.Some, () => OptionalValue<int>.None);

        // Assert
        nullClassVal.Should().BeValid().Which.Should().Be(OptionalValue<Note>.None);
        nullClassFactory.Should().BeValid().Which.Should().Be(OptionalValue<Note>.None);
        validClassVal.Should().BeValid().Which.Should().Be(OptionalValue<Note>.Some(new Note("Hi")));
        validClassFactory.Should().BeValid().Which.Should().Be(OptionalValue<Note>.Some(new Note("Hi")));
        invalidClassVal.Should().HaveErrorFor("Note.Text", "Value cannot be empty.");
        invalidClassFactory.Should().HaveErrorFor("Note.Text", "Value cannot be empty.");

        nullStructVal.Should().BeValid().Which.Should().Be(OptionalValue<int>.None);
        nullStructFactory.Should().BeValid().Which.Should().Be(OptionalValue<int>.None);
        validStructVal.Should().BeValid().Which.Should().Be(OptionalValue<int>.Some(5));
        validStructFactory.Should().BeValid().Which.Should().Be(OptionalValue<int>.Some(5));
        invalidStructVal.Should().HaveErrorFor("LuckyNumber", "Value must be positive.");
        invalidStructFactory.Should().HaveErrorFor("LuckyNumber", "Value must be positive.");
    }

    [Test]
    public async Task MayBeNullWithOnNullFactory_ClassAndStruct_HandlesNullValidAndInvalid()
    {
        // Arrange
        var ct = CancellationToken.None;
        var nullDto = new ContactDto();
        var validDto = new ContactDto { Nickname = "  Bob  ", Note = new NoteDto { Text = "OK" }, LuckyNumber = 3 };
        var invalidDto = new ContactDto { Nickname = "", Note = new NoteDto { Text = "" }, LuckyNumber = -1 };

        // Act
        var classLambdaNull = await nullDto.Nickname.MayBeNull(n => n.Trimmed().NotEmpty(), () => "guest");
        var classLambdaValid = await validDto.Nickname.MayBeNull(n => n.Trimmed().NotEmpty(), () => "guest");
        var classLambdaInvalid = await invalidDto.Nickname.MayBeNull(n => n.Trimmed().NotEmpty(), () => "guest");
        var classMapperNull = await nullDto.Note.MayBeNull(new NoteValiMapper(), ct, () => new Note("default"));
        var classMapperValid = await validDto.Note.MayBeNull(new NoteValiMapper(), ct, () => new Note("default"));
        var classMapperInvalid = await invalidDto.Note.MayBeNull(new NoteValiMapper(), ct, () => new Note("default"));

        var structLambdaNull = await nullDto.LuckyNumber.MayBeNull(n => n.Positive(), () => 1);
        var structLambdaValid = await validDto.LuckyNumber.MayBeNull(n => n.Positive(), () => 1);
        var structLambdaInvalid = await invalidDto.LuckyNumber.MayBeNull(n => n.Positive(), () => 1);
        var structMapperNull = await nullDto.LuckyNumber.MayBeNull(new PositiveIntValiMapper(), ct, () => 1);
        var structMapperValid = await validDto.LuckyNumber.MayBeNull(new PositiveIntValiMapper(), ct, () => 1);
        var structMapperInvalid = await invalidDto.LuckyNumber.MayBeNull(new PositiveIntValiMapper(), ct, () => 1);

        // Assert
        classLambdaNull.Should().BeValid().Which.Should().Be("guest");
        classLambdaValid.Should().BeValid().Which.Should().Be("Bob");
        classLambdaInvalid.Should().HaveErrorFor("Nickname", "Value cannot be empty.");
        classMapperNull.Should().BeValid().Which.Should().Be(new Note("default"));
        classMapperValid.Should().BeValid().Which.Should().Be(new Note("OK"));
        classMapperInvalid.Should().HaveErrorFor("Note.Text", "Value cannot be empty.");

        structLambdaNull.Should().BeValid().Which.Should().Be(1);
        structLambdaValid.Should().BeValid().Which.Should().Be(3);
        structLambdaInvalid.Should().HaveErrorFor("LuckyNumber", "Value must be positive.");
        structMapperNull.Should().BeValid().Which.Should().Be(1);
        structMapperValid.Should().BeValid().Which.Should().Be(3);
        structMapperInvalid.Should().HaveErrorFor("LuckyNumber", "Value must be positive.");
    }

    [Test]
    public async Task ValiMapResultFactories_CreateMappedAndFailedResults()
    {
        // Act
        var mapped = await ValiMapResult.Mapped("hello", "Greeting");
        var failedDirect = await ValiMapResult.Failed<string>("Name", "Required.", "REQ");
        var failedWrapped = await ValiMapResult.Failed<string>(new Failed("Age", "Invalid."));

        // Assert
        mapped.Should().BeValid().Which.Should().Be("hello");
        failedDirect.Should().BeFailed(out var f1);
        f1.Errors.Should().Equal(new ValidationError("Name", "Required.", "REQ"));
        failedWrapped.Should().BeFailed(out var f2);
        f2.Errors.Should().Equal(new ValidationError("Age", "Invalid."));
    }

    [Test]
    public async Task AsyncOnNullAndFallbackOverloads_TaskAndValueTaskWithAndWithoutCancellationToken_WorkAcrossClassAndStruct()
    {
        // Arrange
        var ct = CancellationToken.None;
        var nullDto = new ContactDto();
        var validDto = new ContactDto { Nickname = "  Bob  ", Note = new NoteDto { Text = "OK" }, LuckyNumber = 5 };
        var invalidDto = new ContactDto { Nickname = "", Note = new NoteDto { Text = "" }, LuckyNumber = -1 };

        // Act: MayBeNull async onNull (class & struct, Task & ValueTask, with & without CT)
        var classTaskNull = await nullDto.Nickname.MayBeNull(n => n.Trimmed().NotEmpty(), () => Task.FromResult("t-guest"));
        var classVtNull = await nullDto.Nickname.MayBeNull(n => n.Trimmed().NotEmpty(), async () => { await Task.Yield(); return "vt-guest"; });
        var classTaskValid = await validDto.Nickname.MayBeNull(n => n.Trimmed().NotEmpty(), () => Task.FromResult("t-guest"));
        var classVtValid = await validDto.Nickname.MayBeNull(n => n.Trimmed().NotEmpty(), () => ValueTask.FromResult("vt-guest"));
        var classMapperTaskNull = await nullDto.Note.MayBeNull(new NoteValiMapper(), ct, _ => Task.FromResult(new Note("t-note")));
        var classMapperVtNull = await nullDto.Note.MayBeNull(new NoteValiMapper(), ct, async _ => { await Task.Yield(); return new Note("vt-note"); });
        var classMapperTaskValid = await validDto.Note.MayBeNull(new NoteValiMapper(), ct, _ => Task.FromResult(new Note("t-note")));
        var classMapperVtValid = await validDto.Note.MayBeNull(new NoteValiMapper(), ct, _ => ValueTask.FromResult(new Note("vt-note")));

        var structTaskNull = await nullDto.LuckyNumber.MayBeNull(n => n.Positive(), () => Task.FromResult(11));
        var structVtNull = await nullDto.LuckyNumber.MayBeNull(n => n.Positive(), async () => { await Task.Yield(); return 12; });
        var structTaskValid = await validDto.LuckyNumber.MayBeNull(n => n.Positive(), () => Task.FromResult(11));
        var structVtValid = await validDto.LuckyNumber.MayBeNull(n => n.Positive(), () => ValueTask.FromResult(12));
        var structMapperTaskNull = await nullDto.LuckyNumber.MayBeNull(new PositiveIntValiMapper(), ct, _ => Task.FromResult(13));
        var structMapperVtNull = await nullDto.LuckyNumber.MayBeNull(new PositiveIntValiMapper(), ct, async _ => { await Task.Yield(); return 14; });
        var structMapperTaskValid = await validDto.LuckyNumber.MayBeNull(new PositiveIntValiMapper(), ct, _ => Task.FromResult(13));
        var structMapperVtValid = await validDto.LuckyNumber.MayBeNull(new PositiveIntValiMapper(), ct, _ => ValueTask.FromResult(14));

        // Act: DefaultIfNull async fallback (class & struct)
        var defClassTaskNull = await nullDto.Nickname.MayBeNull().DefaultIfNull(() => Task.FromResult("d-t"));
        var defClassVtNull = await nullDto.Nickname.MayBeNull().DefaultIfNull(async () => { await Task.Yield(); return "d-vt"; });
        var defClassCtTaskNull = await nullDto.Nickname.MayBeNull().DefaultIfNull(_ => Task.FromResult("d-ct-t"), ct);
        var defClassCtVtNull = await nullDto.Nickname.MayBeNull().DefaultIfNull(async _ => { await Task.Yield(); return "d-ct-vt"; }, ct);
        var defClassFail = await invalidDto.Nickname.MayBeNull(n => n.NotEmpty()).DefaultIfNull(() => ValueTask.FromResult("x"));

        var defStructTaskNull = await nullDto.LuckyNumber.MayBeNull().DefaultIfNull(() => Task.FromResult(21));
        var defStructVtNull = await nullDto.LuckyNumber.MayBeNull().DefaultIfNull(async () => { await Task.Yield(); return 22; });
        var defStructCtTaskNull = await nullDto.LuckyNumber.MayBeNull().DefaultIfNull(_ => Task.FromResult(23), ct);
        var defStructCtVtNull = await nullDto.LuckyNumber.MayBeNull().DefaultIfNull(async _ => { await Task.Yield(); return 24; }, ct);
        var defStructFail = await invalidDto.LuckyNumber.MayBeNull(n => n.Positive()).DefaultIfNull(() => ValueTask.FromResult(99));

        // Act: Match async onNull (class & struct)
        var matchClassTaskNull = await nullDto.Note.MayBeNull(new NoteValiMapper(), ct).Match(OptionalValue<Note>.Some, () => Task.FromResult(OptionalValue<Note>.None));
        var matchClassVtNull = await nullDto.Note.MayBeNull(new NoteValiMapper(), ct).Match(OptionalValue<Note>.Some, async () => { await Task.Yield(); return OptionalValue<Note>.None; });
        var matchClassCtTaskNull = await nullDto.Note.MayBeNull(new NoteValiMapper(), ct).Match(OptionalValue<Note>.Some, _ => Task.FromResult(OptionalValue<Note>.None), ct);
        var matchClassCtVtNull = await nullDto.Note.MayBeNull(new NoteValiMapper(), ct).Match(OptionalValue<Note>.Some, async _ => { await Task.Yield(); return OptionalValue<Note>.None; }, ct);
        var matchClassValid = await validDto.Note.MayBeNull(new NoteValiMapper(), ct).Match(OptionalValue<Note>.Some, () => ValueTask.FromResult(OptionalValue<Note>.None));
        var matchClassFail = await invalidDto.Note.MayBeNull(new NoteValiMapper(), ct).Match(OptionalValue<Note>.Some, () => ValueTask.FromResult(OptionalValue<Note>.None));

        var matchStructTaskNull = await nullDto.LuckyNumber.MayBeNull(n => n.Positive()).Match(OptionalValue<int>.Some, () => Task.FromResult(OptionalValue<int>.None));
        var matchStructVtNull = await nullDto.LuckyNumber.MayBeNull(n => n.Positive()).Match(OptionalValue<int>.Some, async () => { await Task.Yield(); return OptionalValue<int>.None; });
        var matchStructCtTaskNull = await nullDto.LuckyNumber.MayBeNull(n => n.Positive()).Match(OptionalValue<int>.Some, _ => Task.FromResult(OptionalValue<int>.None), ct);
        var matchStructCtVtNull = await nullDto.LuckyNumber.MayBeNull(n => n.Positive()).Match(OptionalValue<int>.Some, async _ => { await Task.Yield(); return OptionalValue<int>.None; }, ct);
        var matchStructValid = await validDto.LuckyNumber.MayBeNull(n => n.Positive()).Match(OptionalValue<int>.Some, () => ValueTask.FromResult(OptionalValue<int>.None));
        var matchStructFail = await invalidDto.LuckyNumber.MayBeNull(n => n.Positive()).Match(OptionalValue<int>.Some, () => ValueTask.FromResult(OptionalValue<int>.None));

        // Assert
        classTaskNull.Should().BeValid().Which.Should().Be("t-guest");
        classVtNull.Should().BeValid().Which.Should().Be("vt-guest");
        classTaskValid.Should().BeValid().Which.Should().Be("Bob");
        classVtValid.Should().BeValid().Which.Should().Be("Bob");
        classMapperTaskNull.Should().BeValid().Which.Should().Be(new Note("t-note"));
        classMapperVtNull.Should().BeValid().Which.Should().Be(new Note("vt-note"));
        classMapperTaskValid.Should().BeValid().Which.Should().Be(new Note("OK"));
        classMapperVtValid.Should().BeValid().Which.Should().Be(new Note("OK"));

        structTaskNull.Should().BeValid().Which.Should().Be(11);
        structVtNull.Should().BeValid().Which.Should().Be(12);
        structTaskValid.Should().BeValid().Which.Should().Be(5);
        structVtValid.Should().BeValid().Which.Should().Be(5);
        structMapperTaskNull.Should().BeValid().Which.Should().Be(13);
        structMapperVtNull.Should().BeValid().Which.Should().Be(14);
        structMapperTaskValid.Should().BeValid().Which.Should().Be(5);
        structMapperVtValid.Should().BeValid().Which.Should().Be(5);

        defClassTaskNull.Should().BeValid().Which.Should().Be("d-t");
        defClassVtNull.Should().BeValid().Which.Should().Be("d-vt");
        defClassCtTaskNull.Should().BeValid().Which.Should().Be("d-ct-t");
        defClassCtVtNull.Should().BeValid().Which.Should().Be("d-ct-vt");
        defClassFail.Should().HaveErrorFor("Nickname", "Value cannot be empty.");

        defStructTaskNull.Should().BeValid().Which.Should().Be(21);
        defStructVtNull.Should().BeValid().Which.Should().Be(22);
        defStructCtTaskNull.Should().BeValid().Which.Should().Be(23);
        defStructCtVtNull.Should().BeValid().Which.Should().Be(24);
        defStructFail.Should().HaveErrorFor("LuckyNumber", "Value must be positive.");

        matchClassTaskNull.Should().BeValid().Which.Should().Be(OptionalValue<Note>.None);
        matchClassVtNull.Should().BeValid().Which.Should().Be(OptionalValue<Note>.None);
        matchClassCtTaskNull.Should().BeValid().Which.Should().Be(OptionalValue<Note>.None);
        matchClassCtVtNull.Should().BeValid().Which.Should().Be(OptionalValue<Note>.None);
        matchClassValid.Should().BeValid().Which.Should().Be(OptionalValue<Note>.Some(new Note("OK")));
        matchClassFail.Should().HaveErrorFor("Note.Text", "Value cannot be empty.");

        matchStructTaskNull.Should().BeValid().Which.Should().Be(OptionalValue<int>.None);
        matchStructVtNull.Should().BeValid().Which.Should().Be(OptionalValue<int>.None);
        matchStructCtTaskNull.Should().BeValid().Which.Should().Be(OptionalValue<int>.None);
        matchStructCtVtNull.Should().BeValid().Which.Should().Be(OptionalValue<int>.None);
        matchStructValid.Should().BeValid().Which.Should().Be(OptionalValue<int>.Some(5));
        matchStructFail.Should().HaveErrorFor("LuckyNumber", "Value must be positive.");
    }
}
