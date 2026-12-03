using AwesomeAssertions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Tests.AwersomeExtensions;
using Pinicola.LinqValiMapper.Tests.Basic.Domain;
using Pinicola.LinqValiMapper.Tests.Basic.Dto;
using Pinicola.LinqValiMapper.Tests.Basic.Services;

namespace Pinicola.LinqValiMapper.Tests.Basic;

[TestFixture]
public class BasicTests
{
    private CreateCustomerValiMapper _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _sut = new CreateCustomerValiMapper(new FakeCountryService("Krakozhia", "France"));
    }

    [TestCase(null)]
    [TestCase("Johnny")]
    public async Task ValidCustomer_ReturnsMappedCustomer(string? nickname)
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
                Country = "Krakozhia",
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
                CountryCode = CountryCode.Krakozhia,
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
        var sut = new CreateCustomerValiMapper(new FakeCountryService(unmappedCountry));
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

    [Test]
    public async Task MultipleInvalidProperties_AccumulatesAllFailedProperties()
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
}
