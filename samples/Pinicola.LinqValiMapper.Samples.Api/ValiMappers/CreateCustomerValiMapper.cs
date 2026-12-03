using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.Samples.Api.Domain;
using Pinicola.LinqValiMapper.Samples.Api.Dto;
using Pinicola.LinqValiMapper.Samples.Api.Services;

namespace Pinicola.LinqValiMapper.Samples.Api.ValiMappers;

public class CreateCustomerValiMapper(
    ICountryService countryService,
    IValiMapperStrategyResolver<CountryCode, string, ZipCode> zipCodeStrategy
) : IValiMapper<CreateCustomerDto, CreateCustomer>
{
    public ValueTask<ValiMapResult<CreateCustomer>> ValiMap(CreateCustomerDto dto, CancellationToken cancellationToken) =>
        from firstName in dto.FirstName.NotEmpty()
        from lastName in dto.LastName
        from nickname in dto.Nickname.MayBeNull()
        from age in dto.Age.Positive()
        from address in dto.Address.ValiMap(address =>
            from street in address.Street.NotEmpty()
            from city in address.City.NotEmpty()
            from country in address.Country.NotEmpty().Must(countryService.IsValidCountryAsync, cancellationToken).ToEnum<CountryCode>()
            from zipCode in address.ZipCode.ValiMap(zipCodeStrategy, country, cancellationToken)
            select new CustomerAddress
            {
                Street = street,
                City = city,
                Country = country,
                ZipCode = zipCode,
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
