namespace Pinicola.LinqValiMapper.Samples.Collections.Dto;

public class CreateOrderDto
{
    public List<string> Tags { get; set; } = null!;
    public List<OrderLineDto> Lines { get; set; } = null!;
}
