using AwesomeAssertions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions;

namespace Pinicola.LinqValiMapper.Tests.Extensions;

[TestFixture]
public class ValiMapResultAssertionsTests
{
    [Test]
    public void BeValid_SupportsAndWhichChaining()
    {
        // Arrange
        ValiMapResult<string> sut = new Mapped<string>("hello");

        // Act & Assert
        sut.Should().BeValid().Which.Should().Be("hello");
    }

    [Test]
    public void HaveErrorForAndNotHaveErrorFor_SupportFluentChaining()
    {
        // Arrange
        ValiMapResult<string> sut = new Failed([
            new ValidationError("Address.ZipCode", "Invalid French zip code.", "ZIP_FR"),
            new ValidationError("FirstName", "Value cannot be empty."),
        ]);

        // Act & Assert
        sut.Should()
            .BeFailed()
            .And.HaveErrorFor("Address.ZipCode", "Invalid French zip code.", "ZIP_FR")
            .And.HaveErrorFor("FirstName")
            .And.NotHaveErrorFor("LastName");
    }

    [Test]
    public void HaveErrorFor_WhenPropertyMissing_ThrowsAssertionException()
    {
        // Arrange
        ValiMapResult<string> sut = new Failed("FirstName", "Value cannot be empty.");

        // Act
        var act = () => sut.Should().HaveErrorFor("Address.ZipCode");

        // Assert
        act.Should().Throw<AssertionException>()
            .WithMessage("*Address.ZipCode*");
    }
}
