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
    }

    public record CreateCustomer
    {
        public required string Name { get; init; }
    }

    [Test]
    public void ValidName_ReturnsMappedCustomer()
    {
        // Arrange
        var dto = new CreateCustomerDto { Name = "John Doe" };
        var expected = new CreateCustomer { Name = "John Doe" };

        // Act
        ValiMapResult<CreateCustomer> actual = (
            from name in dto.Name.NotNull().NotEmpty()
            select new CreateCustomer { Name = name }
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
        var dto = new CreateCustomerDto { Name = invalidName! };

        // Act
        ValiMapResult<CreateCustomer> actual = (
            from name in dto.Name.NotNull().NotEmpty()
            select new CreateCustomer { Name = name }
        );

        // Assert
        actual.Should().BeFailed();
    }
}
