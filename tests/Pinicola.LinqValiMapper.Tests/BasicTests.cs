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
    }

    public record CreateCustomer
    {
        public required string Name { get; init; }
        public required int Age { get; init; }
    }

    [Test]
    public void ValidCustomer_ReturnsMappedCustomer()
    {
        // Arrange
        var dto = new CreateCustomerDto { Name = "John Doe", Age = 42 };
        var expected = new CreateCustomer { Name = "John Doe", Age = 42 };

        // Act
        ValiMapResult<CreateCustomer> actual = (
            from name in dto.Name.NotNull().NotEmpty()
            from age in dto.Age.Positive()
            select new CreateCustomer { Name = name, Age = age }
        );

        // Assert
        actual.Should().BeValid(out var result);
        result.Should().Be(expected);
    }

    [TestCase(null)]
    [TestCase("")]
    public void NullOrEmptyName_ReturnsFailed(string? invalidName)
    {
        // Arrange
        var dto = new CreateCustomerDto { Name = invalidName!, Age = 42 };

        // Act
        ValiMapResult<CreateCustomer> actual = (
            from name in dto.Name.NotNull().NotEmpty()
            from age in dto.Age.Positive()
            select new CreateCustomer { Name = name, Age = age }
        );

        // Assert
        actual.Should().BeFailed();
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void NonPositiveAge_ReturnsFailed(int invalidAge)
    {
        // Arrange
        var dto = new CreateCustomerDto { Name = "John Doe", Age = invalidAge };

        // Act
        ValiMapResult<CreateCustomer> actual = (
            from name in dto.Name.NotNull().NotEmpty()
            from age in dto.Age.Positive()
            select new CreateCustomer { Name = name, Age = age }
        );

        // Assert
        actual.Should().BeFailed();
    }
}
