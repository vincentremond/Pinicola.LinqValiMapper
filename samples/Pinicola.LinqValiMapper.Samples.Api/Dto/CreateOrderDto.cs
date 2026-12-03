namespace Pinicola.LinqValiMapper.Samples.Api.Dto;

public class CreateOrderDto
{
    public List<string> Tags { get; set; } = null!;
    public List<OrderLineDto> Lines { get; set; } = null!;
}
