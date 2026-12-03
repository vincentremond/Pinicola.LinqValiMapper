namespace Pinicola.LinqValiMapper.Samples.Basic.Dto;

public class CreateCustomerDto
{
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string? Nickname { get; set; }
    public int Age { get; set; }
    public CustomerAddressDto Address { get; set; } = null!;
}
