using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.AspNetCore.Tests;

[TestFixture]
public class ValiMapperModelStateExtensionsTests
{
    private sealed class AddressDto
    {
        public string ZipCode { get; set; } = null!;
    }

    private sealed class CreateUserDto
    {
        public string FirstName { get; set; } = null!;
        public int Age { get; set; }
        public AddressDto Address { get; set; } = null!;
    }

    private sealed record UserAddress(string ZipCode);

    private sealed record CreateUser(string FirstName, int Age, UserAddress Address);

    private sealed class CreateUserValiMapper : IValiMapper<CreateUserDto, CreateUser>
    {
        public ValueTask<ValiMapResult<CreateUser>> ValiMap(CreateUserDto dto, CancellationToken cancellationToken) =>
            from firstName in dto.FirstName.NotEmpty()
            from age in dto.Age.Positive()
            from address in dto.Address.ValiMap(a =>
                from zipCode in a.ZipCode.NotEmpty().HasLength(5)
                select new UserAddress(zipCode)
            )
            select new CreateUser(firstName, age, address);
    }

    private sealed class UsersController(IValiMapper<CreateUserDto, CreateUser> mapper) : ControllerBase
    {
        public async Task<IActionResult> Create(CreateUserDto dto, CancellationToken cancellationToken)
        {
            var result = await mapper.ValiMap(dto, cancellationToken);
            if (!result.TryGetMapped(out var user, ModelState))
            {
                return ValidationProblem(ModelState);
            }

            return Ok(user);
        }
    }

    [Test]
    public void FailedAddToModelState_WithoutPrefix_PopulatesModelStateByPropertyPath()
    {
        // Arrange
        var failed = new Failed(
        [
            new ValidationError("FirstName", "Value cannot be empty."),
            new ValidationError("FirstName", "Minimum length is 2."),
            new ValidationError("Address.ZipCode", "Invalid zip code."),
        ]);
        var modelState = new ModelStateDictionary();

        // Act
        failed.AddToModelState(modelState);

        // Assert
        modelState.IsValid.Should().BeFalse();
        modelState.ErrorCount.Should().Be(3);
        modelState["FirstName"]!.Errors.Select(e => e.ErrorMessage)
            .Should().Equal("Value cannot be empty.", "Minimum length is 2.");
        modelState["Address.ZipCode"]!.Errors.Select(e => e.ErrorMessage)
            .Should().Equal("Invalid zip code.");
    }

    [Test]
    public void FailedAddToModelState_WithPrefix_PrefixesKeysAndHandlesRootError()
    {
        // Arrange
        var failed = new Failed(
        [
            new ValidationError("", "User payload is invalid."),
            new ValidationError("Address.ZipCode", "Invalid zip code."),
        ]);
        var modelState = new ModelStateDictionary();

        // Act
        failed.AddToModelState(modelState, prefix: "User");

        // Assert
        modelState.IsValid.Should().BeFalse();
        modelState["User"]!.Errors.Select(e => e.ErrorMessage)
            .Should().Equal("User payload is invalid.");
        modelState["User.Address.ZipCode"]!.Errors.Select(e => e.ErrorMessage)
            .Should().Equal("Invalid zip code.");
    }

    [Test]
    public void ResultAddToModelState_WhenMapped_LeavesModelStateValid()
    {
        // Arrange
        ValiMapResult<int> result = new Mapped<int>(42, "Age");
        var modelState = new ModelStateDictionary();

        // Act
        result.AddToModelState(modelState);

        // Assert
        modelState.IsValid.Should().BeTrue();
        modelState.ErrorCount.Should().Be(0);
    }

    [Test]
    public async Task ControllerManualValidation_WhenValid_ReturnsOkWithMappedDomainModel()
    {
        // Arrange
        var controller = new UsersController(new CreateUserValiMapper());
        var dto = new CreateUserDto
        {
            FirstName = "Jane",
            Age = 32,
            Address = new AddressDto { ZipCode = "75001" },
        };

        // Act
        var actionResult = await controller.Create(dto, CancellationToken.None);

        // Assert
        controller.ModelState.IsValid.Should().BeTrue();
        var ok = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        var user = ok.Value.Should().BeOfType<CreateUser>().Subject;
        user.Should().Be(new CreateUser("Jane", 32, new UserAddress("75001")));
    }

    [Test]
    public async Task ControllerManualValidation_WhenInvalid_PopulatesModelStateAndReturnsValidationProblem()
    {
        // Arrange
        var controller = new UsersController(new CreateUserValiMapper());
        var dto = new CreateUserDto
        {
            FirstName = "",
            Age = 0,
            Address = new AddressDto { ZipCode = "ABC" },
        };

        // Act
        var actionResult = await controller.Create(dto, CancellationToken.None);

        // Assert
        controller.ModelState.IsValid.Should().BeFalse();
        var objectResult = actionResult.Should().BeOfType<ObjectResult>().Subject;
        var details = objectResult.Value.Should().BeOfType<ValidationProblemDetails>().Subject;
        details.Errors.Should().ContainKey("FirstName");
        details.Errors.Should().ContainKey("Age");
        details.Errors.Should().ContainKey("Address.ZipCode");
    }
}
