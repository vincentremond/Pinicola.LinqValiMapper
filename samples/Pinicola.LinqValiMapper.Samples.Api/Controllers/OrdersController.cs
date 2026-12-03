using Microsoft.AspNetCore.Mvc;
using Pinicola.LinqValiMapper.AspNetCore;
using Pinicola.LinqValiMapper.Samples.Api.Domain;
using Pinicola.LinqValiMapper.Samples.Api.Dto;

namespace Pinicola.LinqValiMapper.Samples.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController(
    IValiMapper<CreateOrderDto, CreateOrder> createOrderMapper
) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CreateOrder>> Create(
        CreateOrderDto dto,
        CancellationToken cancellationToken
    )
    {
        var result = await createOrderMapper.ValiMap(dto, cancellationToken);
        if (!result.TryGetMapped(out var order, ModelState))
        {
            return ValidationProblem(ModelState);
        }

        return Created("/api/orders/1", order);
    }
}
