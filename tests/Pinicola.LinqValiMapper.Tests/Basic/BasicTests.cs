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
    public async Task ValidCustomer_ReturnsMappedCustomer()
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
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeValid(out var result);
        result.Should().Be(expected);
    }

    [TestCase(null)]
    [TestCase("")]
    public async Task NullOrEmptyName_ReturnsFailed(string? invalidName)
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
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed();
    }

    [TestCase(0)]
    [TestCase(-1)]
    public async Task NonPositiveAge_ReturnsFailed(int invalidAge)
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
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed();
    }

    [Test]
    public async Task NullAddress_ReturnsFailed()
    {
        // Arrange
        var dto = new CreateCustomerDto
        {
            Name = "John Doe",
            Age = 42,
            Address = null!,
        };

        // Act
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed();
    }

    [TestCase(null)]
    [TestCase("")]
    public async Task NullOrEmptyAddressStreet_ReturnsFailed(string? invalidStreet)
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
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed();
    }

    [TestCase(null)]
    [TestCase("")]
    public async Task NullOrEmptyAddressCity_ReturnsFailed(string? invalidCity)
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
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed();
    }

    [TestCase(null)]
    [TestCase("")]
    public async Task NullOrEmptyAddressCountry_ReturnsFailed(string? invalidCountry)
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
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed();
    }

    [Test]
    public async Task InvalidAddressCountry_ReturnsFailed()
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
        var actual = await _sut.ValiMap(dto, CancellationToken.None);

        // Assert
        actual.Should().BeFailed();
    }
}
