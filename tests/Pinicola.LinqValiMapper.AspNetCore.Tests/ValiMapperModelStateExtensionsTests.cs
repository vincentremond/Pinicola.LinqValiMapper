using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using Pinicola.LinqValiMapper.DependencyInjection;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Samples.Basic;
using Pinicola.LinqValiMapper.Samples.Basic.Domain;
using Pinicola.LinqValiMapper.Samples.Basic.Dto;
using Pinicola.LinqValiMapper.Samples.Basic.Services;

namespace Pinicola.LinqValiMapper.AspNetCore.Tests;

[TestFixture]
public class ValiMapperModelStateExtensionsTests
{
    private sealed class CustomersController(IValiMapper<CreateCustomerDto, CreateCustomer> mapper) : ControllerBase
    {
        public async Task<IActionResult> Create(CreateCustomerDto dto, CancellationToken cancellationToken)
        {
            var result = await mapper.ValiMap(dto, cancellationToken);
            if (!result.TryGetMapped(out var customer, ModelState))
            {
                return ValidationProblem(ModelState);
            }

            return Ok(customer);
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
            new ValidationError("Address.ZipCode", "Invalid French zip code."),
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
            .Should().Equal("Invalid French zip code.");
    }

    [Test]
    public void FailedAddToModelState_WithPrefix_PrefixesKeysAndHandlesRootError()
    {
        // Arrange
        var failed = new Failed(
        [
            new ValidationError("", "Customer payload is invalid."),
            new ValidationError("Address.ZipCode", "Invalid French zip code."),
        ]);
        var modelState = new ModelStateDictionary();

        // Act
        failed.AddToModelState(modelState, prefix: "Customer");

        // Assert
        modelState.IsValid.Should().BeFalse();
        modelState["Customer"]!.Errors.Select(e => e.ErrorMessage)
            .Should().Equal("Customer payload is invalid.");
        modelState["Customer.Address.ZipCode"]!.Errors.Select(e => e.ErrorMessage)
            .Should().Equal("Invalid French zip code.");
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
        var mapper = CreateSampleCustomerMapper();
        var controller = new CustomersController(mapper);
        var dto = new CreateCustomerDto
        {
            FirstName = "Jane",
            LastName = "Doe",
            Age = 32,
            Address = new CustomerAddressDto
            {
                Street = "10 Rue de Rivoli",
                City = "Paris",
                ZipCode = "75001",
                Country = "France",
            },
        };

        // Act
        var actionResult = await controller.Create(dto, CancellationToken.None);

        // Assert
        controller.ModelState.IsValid.Should().BeTrue();
        var ok = actionResult.Should().BeOfType<OkObjectResult>().Subject;
        var customer = ok.Value.Should().BeOfType<CreateCustomer>().Subject;
        customer.FirstName.Should().Be("Jane");
        customer.Address.ZipCode.Value.Should().Be("75001");
    }

    [Test]
    public async Task ControllerManualValidation_WhenInvalid_PopulatesModelStateAndReturnsValidationProblem()
    {
        // Arrange
        var mapper = CreateSampleCustomerMapper();
        var controller = new CustomersController(mapper);
        var dto = new CreateCustomerDto
        {
            FirstName = "",
            LastName = "Doe",
            Age = 0,
            Address = new CustomerAddressDto
            {
                Street = "10 Rue de Rivoli",
                City = "Paris",
                ZipCode = "ABC",
                Country = "France",
            },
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

    private static IValiMapper<CreateCustomerDto, CreateCustomer> CreateSampleCustomerMapper()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICountryService>(new FakeCountryService("France", "Krakozhia"));
        services.AddValiMappersFromAssemblyContaining<CreateCustomerValiMapper>();
        return services.BuildServiceProvider().GetRequiredService<IValiMapper<CreateCustomerDto, CreateCustomer>>();
    }
}
