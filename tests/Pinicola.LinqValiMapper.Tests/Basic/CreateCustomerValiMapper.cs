using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Tests.Basic.Domain;
using Pinicola.LinqValiMapper.Tests.Basic.Dto;
using Pinicola.LinqValiMapper.Tests.Basic.Services;

namespace Pinicola.LinqValiMapper.Tests.Basic;

public class CreateCustomerValiMapper(ICountryService countryService) : IValiMapper<CreateCustomerDto, CreateCustomer>
{
    public ValueTask<ValiMapResult<CreateCustomer>> ValiMap(CreateCustomerDto dto, CancellationToken cancellationToken) =>
        from firstName in dto.FirstName.NotEmpty()
        from lastName in dto.LastName
        from nickname in dto.Nickname.MayBeNull()
        from age in dto.Age.Positive()
        from address in dto.Address.ValiMap(address =>
            from street in address.Street.NotEmpty()
            from city in address.City.NotEmpty()
            from countryCode in address.Country.NotEmpty().Must(countryService.IsValidCountryAsync, cancellationToken).ToEnum<CountryCode>()
            select new CustomerAddress
            {
                Street = street,
                City = city,
                CountryCode = countryCode,
            }
        )
        select new CreateCustomer
        {
            FirstName = firstName,
            LastName = lastName,
            Nickname = nickname,
            Age = age,
            Address = address,
        };
}
