namespace Pinicola.LinqValiMapper.Tests.Basic.Dto;

public class CreateCustomerDto
{
    public string Name { get; set; } = null!;
    public int Age { get; set; }
    public CustomerAddressDto Address { get; set; } = null!;
}
