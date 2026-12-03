using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Samples.Collections.Domain;
using Pinicola.LinqValiMapper.Samples.Collections.Dto;

namespace Pinicola.LinqValiMapper.Samples.Collections;

public class CreateOrderValiMapper(IValiMapper<OrderLineDto, OrderLine> lineMapper)
    : IValiMapper<CreateOrderDto, CreateOrder>
{
    public ValueTask<ValiMapResult<CreateOrder>> ValiMap(CreateOrderDto dto, CancellationToken cancellationToken) =>
        from tags in dto.Tags.ValiMapEach(tag => tag.NotEmpty())
        from lines in dto.Lines.NotEmpty().ValiMapEach(lineMapper, cancellationToken)
        select new CreateOrder
        {
            Tags = tags,
            Lines = lines,
        };
}
