using AwesomeAssertions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Samples.Api.Domain;
using Pinicola.LinqValiMapper.Samples.Api.Dto;
using Pinicola.LinqValiMapper.Samples.Api.Services;
using Pinicola.LinqValiMapper.Samples.Api.ValiMappers;
using Pinicola.LinqValiMapper.Samples.Api.ValiMappers.ZipCodes;
using Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions;

namespace Pinicola.LinqValiMapper.Samples.Api.Tests.ValiMappers;

[TestFixture]
public class BasicTests
{
    private CreateCustomerValiMapper _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _sut = CreateSut(new FakeCountryService("Krakozhia", "France"));
    }

    private static CreateCustomerValiMapper CreateSut(ICountryService countryService) =>
        new(
            countryService,
            new ValiMapperStrategyResolver<CountryCode, string, ZipCode>([
                new FranceZipCodeValiMapper(),
                new KrakozhiaZipCodeValiMapper(),
            ])
        );

    [TestCase("Krakozhia", "KR-1234", CountryCode.Krakozhia, null)]
    [TestCase("France", "75001", CountryCode.France, "Johnny")]
    public async Task ValidCustomer_ReturnsMappedCustomer(
        string country,
        string zipCode,
        CountryCode expectedCountry,
        string? nickname
    )
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            FirstName = "John",
            LastName = "Doe",
            Nickname = nickname,
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = "Anytown",
                Country = country,
                ZipCode = zipCode,
            },
        };
        var expected = new CreateCustomer
        {
            FirstName = "John",
            LastName = "Doe",
            Nickname = nickname,
            Age = 42,
            Address = new CustomerAddress
            {
                Street = "123 Main St",
                City = "Anytown",
                Country = expectedCountry,
                ZipCode = new ZipCode(zipCode),
            },
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeValid(out var result);
        result.Should().Be(expected);
    }

    [TestCase(null, "Value cannot be null.")]
    [TestCase("", "Value cannot be empty.")]
    public async Task NullOrEmptyFirstName_ReturnsFailed(string? invalidFirstName, string expectedMessage)
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            FirstName = invalidFirstName!,
            LastName = "Doe",
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = "Anytown",
                Country = "Krakozhia",
                ZipCode = "KR-1234",
            },
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().BeEquivalentTo([
            new ValidationError("FirstName", expectedMessage),
        ]);
    }

    [Test]
    public async Task NullLastName_ReturnsFailed()
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            FirstName = "John",
            LastName = null!,
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = "Anytown",
                Country = "Krakozhia",
                ZipCode = "KR-1234",
            },
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().BeEquivalentTo([
            new ValidationError("LastName", "Value cannot be null."),
        ]);
    }

    [Test]
    public async Task EmptyLastName_IsAllowedWhenOnlyImplicitNotNull()
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            FirstName = "John",
            LastName = "",
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = "Anytown",
                Country = "Krakozhia",
                ZipCode = "KR-1234",
            },
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeValid(out var result);
        result.LastName.Should().BeEmpty();
    }

    [TestCase(0)]
    [TestCase(-1)]
    public async Task NonPositiveAge_ReturnsFailed(int invalidAge)
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            FirstName = "John",
            LastName = "Doe",
            Age = invalidAge,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = "Anytown",
                Country = "Krakozhia",
                ZipCode = "KR-1234",
            },
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().BeEquivalentTo([
            new ValidationError("Age", "Value must be positive."),
        ]);
    }

    [Test]
    public async Task NullAddress_ReturnsFailed()
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            FirstName = "John",
            LastName = "Doe",
            Age = 42,
            Address = null!,
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().BeEquivalentTo([
            new ValidationError("Address", "Value cannot be null."),
        ]);
    }

    [TestCase(null, "Value cannot be null.")]
    [TestCase("", "Value cannot be empty.")]
    public async Task NullOrEmptyAddressStreet_ReturnsFailed(string? invalidStreet, string expectedMessage)
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            FirstName = "John",
            LastName = "Doe",
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = invalidStreet!,
                City = "Anytown",
                Country = "Krakozhia",
                ZipCode = "KR-1234",
            },
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().BeEquivalentTo([
            new ValidationError("Address.Street", expectedMessage),
        ]);
    }

    [TestCase(null, "Value cannot be null.")]
    [TestCase("", "Value cannot be empty.")]
    public async Task NullOrEmptyAddressCity_ReturnsFailed(string? invalidCity, string expectedMessage)
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            FirstName = "John",
            LastName = "Doe",
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = invalidCity!,
                Country = "Krakozhia",
                ZipCode = "KR-1234",
            },
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().BeEquivalentTo([
            new ValidationError("Address.City", expectedMessage),
        ]);
    }

    [TestCase(null, "Value cannot be null.")]
    [TestCase("", "Value cannot be empty.")]
    public async Task NullOrEmptyAddressCountry_ReturnsFailed(string? invalidCountry, string expectedMessage)
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            FirstName = "John",
            LastName = "Doe",
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = "Anytown",
                Country = invalidCountry!,
                ZipCode = "KR-1234",
            },
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().BeEquivalentTo([
            new ValidationError("Address.Country", expectedMessage),
        ]);
    }

    [Test]
    public async Task InvalidAddressCountry_ReturnsFailed()
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            FirstName = "John",
            LastName = "Doe",
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = "Anytown",
                Country = "Atlantis",
                ZipCode = "KR-1234",
            },
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().BeEquivalentTo([
            new ValidationError("Address.Country", "The specified condition was not met."),
        ]);
    }

    [TestCase("NotInEnum")]
    [TestCase("999")]
    public async Task UnmappedEnumAddressCountry_ReturnsFailed(string unmappedCountry)
    {
        // Arrange
        var sut = CreateSut(new FakeCountryService(unmappedCountry));
        var dto = new CreateCustomerDto
        {
            FirstName = "John",
            LastName = "Doe",
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = "Anytown",
                Country = unmappedCountry,
                ZipCode = "KR-1234",
            },
        };

        // Act
        var actual = await sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().BeEquivalentTo([
            new ValidationError("Address.Country", "Value is not a valid CountryCode."),
        ]);
    }

    [TestCase("France", null, "Value cannot be null.")]
    [TestCase("France", "", "Value cannot be empty.")]
    [TestCase("France", "KR-1234", "Invalid French zip code.")]
    [TestCase("Krakozhia", "75001", "Invalid Krakozhia zip code.")]
    public async Task InvalidAddressZipCodeForCountry_ReturnsCountrySpecificError(
        string country,
        string? invalidZipCode,
        string expectedMessage
    )
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            FirstName = "John",
            LastName = "Doe",
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = "Anytown",
                Country = country,
                ZipCode = invalidZipCode!,
            },
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().BeEquivalentTo([
            new ValidationError("Address.ZipCode", expectedMessage),
        ]);
    }

    [Test]
    public async Task MissingZipCodeStrategyForCountry_ReturnsFailed()
    {
        // Arrange
        var sut = new CreateCustomerValiMapper(
            new FakeCountryService("France"),
            new ValiMapperStrategyResolver<CountryCode, string, ZipCode>([
                new KrakozhiaZipCodeValiMapper(),
            ])
        );
        var dto = new CreateCustomerDto
        {
            FirstName = "John",
            LastName = "Doe",
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = "Paris",
                Country = "France",
                ZipCode = "75001",
            },
        };

        // Act
        var actual = await sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().BeEquivalentTo([
            new ValidationError("Address.ZipCode", "No validation strategy registered for 'France'."),
        ]);
    }

    [Test]
    public async Task MultipleInvalidProperties_WhenCountryInvalid_SkipsCountryDependentZipValidation()
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            FirstName = "",
            LastName = null!,
            Age = -5,
            Address = new CustomerAddressDto
            {
                Street = "",
                City = null!,
                Country = "Atlantis",
                ZipCode = "BAD",
            },
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("FirstName", "Value cannot be empty."),
            new ValidationError("LastName", "Value cannot be null."),
            new ValidationError("Age", "Value must be positive."),
            new ValidationError("Address.Street", "Value cannot be empty."),
            new ValidationError("Address.City", "Value cannot be null."),
            new ValidationError("Address.Country", "The specified condition was not met.")
        );
    }

    [Test]
    public async Task MultipleInvalidProperties_WhenCountryValid_AccumulatesZipValidationToo()
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            FirstName = "",
            LastName = null!,
            Age = -5,
            Address = new CustomerAddressDto
            {
                Street = "",
                City = null!,
                Country = "France",
                ZipCode = "KR-1234",
            },
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed(out var failed);
        failed.Errors.Should().Equal(
            new ValidationError("FirstName", "Value cannot be empty."),
            new ValidationError("LastName", "Value cannot be null."),
            new ValidationError("Age", "Value must be positive."),
            new ValidationError("Address.Street", "Value cannot be empty."),
            new ValidationError("Address.City", "Value cannot be null."),
            new ValidationError("Address.ZipCode", "Invalid French zip code.")
        );
    }
}
