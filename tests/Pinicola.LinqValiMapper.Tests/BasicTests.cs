using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Tests.AwersomeExtensions;

namespace Pinicola.LinqValiMapper.Tests;

[TestFixture]
public class BasicTests
{
    public class CreateCustomerDto
    {
        public string Name { get; set; } = null!;
        public int Age { get; set; }
        public CustomerAddressDto Address { get; set; } = null!;
    }

    public class CustomerAddressDto
    {
        public string Street { get; set; } = null!;
        public string City { get; set; } = null!;
    }

    public record CreateCustomer
    {
        public required string Name { get; init; }
        public required int Age { get; init; }
        public required CustomerAddress Address { get; init; }
    }

    public record CustomerAddress
    {
        public required string Street { get; init; }
        public required string City { get; init; }
    }

    private static ValiMapResult<CreateCustomer> ValiMap(CreateCustomerDto dto) =>
        from name in dto.Name.NotNull().NotEmpty()
        from age in dto.Age.Positive()
        from address in dto.Address.NotNull().ValiMap(address =>
            from street in address.Street.NotNull().NotEmpty()
            from city in address.City.NotNull().NotEmpty()
            select new CustomerAddress
            {
                Street = street,
                City = city,
            }
        )
        select new CreateCustomer
        {
            Name = name,
            Age = age,
            Address = address,
        };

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
            },
        };

        // Act
        var actual = ValiMap(dto);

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
            },
        };

        // Act
        var actual = ValiMap(dto);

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
            },
        };

        // Act
        var actual = ValiMap(dto);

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
        var actual = ValiMap(dto);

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
            },
        };

        // Act
        var actual = ValiMap(dto);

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
            },
        };

        // Act
        var actual = ValiMap(dto);

        // Assert
        actual.Should().BeFailed();
    }
}
