using AwesomeAssertions;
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

    [Test]
    public void ValidCustomer_ReturnsMappedCustomer()
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            Name = "John Doe",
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
            Name = "John Doe",
            Age = 42,
            Address = new CustomerAddress
            {
                Street = "123 Main St",
                City = "Anytown",
                Country = "Krakozhia",
            },
        };

        // Act
        var actual = _sut.ValiMap(dto);

        // Assert
        actual.Should().BeValid(out var result);
        result.Should().Be(expected);
    }

    [TestCase(null)]
    [TestCase("")]
    public void NullOrEmptyName_ReturnsFailed(string? invalidName)
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            Name = invalidName!,
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = "Anytown",
                Country = "Krakozhia",
            },
        };

        // Act
        var actual = _sut.ValiMap(dto);

        // Assert
        actual.Should().BeFailed();
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void NonPositiveAge_ReturnsFailed(int invalidAge)
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            Name = "John Doe",
            Age = invalidAge,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = "Anytown",
                Country = "Krakozhia",
            },
        };

        // Act
        var actual = _sut.ValiMap(dto);

        // Assert
        actual.Should().BeFailed();
    }

    [Test]
    public void NullAddress_ReturnsFailed()
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            Name = "John Doe",
            Age = 42,
            Address = null!,
        };

        // Act
        var actual = _sut.ValiMap(dto);

        // Assert
        actual.Should().BeFailed();
    }

    [TestCase(null)]
    [TestCase("")]
    public void NullOrEmptyAddressStreet_ReturnsFailed(string? invalidStreet)
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            Name = "John Doe",
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = invalidStreet!,
                City = "Anytown",
                Country = "Krakozhia",
            },
        };

        // Act
        var actual = _sut.ValiMap(dto);

        // Assert
        actual.Should().BeFailed();
    }

    [TestCase(null)]
    [TestCase("")]
    public void NullOrEmptyAddressCity_ReturnsFailed(string? invalidCity)
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            Name = "John Doe",
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = invalidCity!,
                Country = "Krakozhia",
            },
        };

        // Act
        var actual = _sut.ValiMap(dto);

        // Assert
        actual.Should().BeFailed();
    }

    [TestCase(null)]
    [TestCase("")]
    public void NullOrEmptyAddressCountry_ReturnsFailed(string? invalidCountry)
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            Name = "John Doe",
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = "Anytown",
                Country = invalidCountry!,
            },
        };

        // Act
        var actual = _sut.ValiMap(dto);

        // Assert
        actual.Should().BeFailed();
    }

    [Test]
    public void InvalidAddressCountry_ReturnsFailed()
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            Name = "John Doe",
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = "Anytown",
                Country = "Atlantis",
            },
        };

        // Act
        var actual = _sut.ValiMap(dto);

        // Assert
        actual.Should().BeFailed();
    }
}