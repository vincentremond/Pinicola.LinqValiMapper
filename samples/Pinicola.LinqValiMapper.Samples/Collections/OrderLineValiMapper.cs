using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Samples.Collections.Domain;
using Pinicola.LinqValiMapper.Samples.Collections.Dto;

namespace Pinicola.LinqValiMapper.Samples.Collections;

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
