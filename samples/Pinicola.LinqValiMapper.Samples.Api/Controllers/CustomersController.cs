using Microsoft.AspNetCore.Mvc;
using Pinicola.LinqValiMapper.AspNetCore;
using Pinicola.LinqValiMapper.Samples.Api.Domain;
using Pinicola.LinqValiMapper.Samples.Api.Dto;

namespace Pinicola.LinqValiMapper.Samples.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CustomersController(
    IValiMapper<CreateCustomerDto, CreateCustomer> createCustomerMapper
) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CreateCustomer>> Create(
        CreateCustomerDto dto,
        CancellationToken cancellationToken
    )
    {
        var result = await createCustomerMapper.ValiMap(dto, cancellationToken);
        if (!result.TryGetMapped(out var customer, ModelState))
        {
            return ValidationProblem(ModelState);
        }

        return Created($"/api/customers/{Uri.EscapeDataString(customer.LastName)}", customer);
    }
}
