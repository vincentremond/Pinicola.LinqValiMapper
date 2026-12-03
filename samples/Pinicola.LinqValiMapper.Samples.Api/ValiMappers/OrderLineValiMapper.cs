using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Samples.Api.Domain;
using Pinicola.LinqValiMapper.Samples.Api.Dto;

namespace Pinicola.LinqValiMapper.Samples.Api.ValiMappers;

public class OrderLineValiMapper : IValiMapper<OrderLineDto, OrderLine>
{
    public ValueTask<ValiMapResult<OrderLine>> ValiMap(OrderLineDto dto, CancellationToken cancellationToken) =>
        from sku in dto.Sku.NotEmpty()
        from quantity in dto.Quantity.Positive()
        select new OrderLine
        {
            Sku = sku,
            Quantity = quantity,
        };
}
