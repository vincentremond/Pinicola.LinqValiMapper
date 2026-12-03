using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Tests.AwersomeExtensions;

namespace Pinicola.LinqValiMapper.Tests.Extensions;

[TestFixture]
public class ErrorAndLinqWhereTests
{
    [Test]
    public void ToDictionary_GroupsMultipleMessagesByPropertyPath()
    {
        // Arrange
        var failed = new Failed([
            new ValidationError("FirstName", "Value cannot be empty."),
            new ValidationError("Address.ZipCode", "Invalid zip code."),
            new ValidationError("Address.ZipCode", "Zip code is blocked."),
        ]);

        // Act
        var dictionary = failed.ToDictionary();

        // Assert
        dictionary.Should().HaveCount(2);
        dictionary["FirstName"].Should().Equal("Value cannot be empty.");
        dictionary["Address.ZipCode"].Should().Equal("Invalid zip code.", "Zip code is blocked.");
    }
}
