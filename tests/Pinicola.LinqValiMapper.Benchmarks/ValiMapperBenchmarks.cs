using BenchmarkDotNet.Attributes;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Benchmarks;

public class ValiMapperBenchmarks
{
    private CreateCustomerValiMapper _syncCompletingMapper = null!;
    private CreateCustomerValiMapper _yieldingMapper = null!;
    private CreateCustomerDto _validDto = null!;
    private CreateCustomerDto _invalidCountryDto = null!;

    [GlobalSetup]
    public void Setup()
    {
        var flags = typeof(ValiMapResultLinqExtensions)
            .GetMethod(nameof(ValiMapResultLinqExtensions.Select))!
            .MethodImplementationFlags;
        Console.WriteLine($"[Setup] ValiMapResultLinqExtensions.Select MethodImplementationFlags = {flags}");

        _syncCompletingMapper = new CreateCustomerValiMapper(new SyncCountryService("Krakozhia", "France"));
        _yieldingMapper = new CreateCustomerValiMapper(new YieldingCountryService("Krakozhia", "France"));

        _validDto = new CreateCustomerDto
        {
            Name = "John Doe",
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = "Anytown",
                Country = "Krakozhia",
            },
        };

        _invalidCountryDto = new CreateCustomerDto
        {
            Name = "John Doe",
            Age = 42,
            Address = new CustomerAddressDto
            {
                Street = "123 Main St",
                City = "Anytown",
                Country = "Atlantis",
            },
        };
    }

    [Benchmark]
    public async ValueTask<ValiMapResult<CreateCustomer>> ValidCustomer_CompletedSync() =>
        await _syncCompletingMapper.ValiMap(_validDto, CancellationToken.None);

    [Benchmark]
    public async ValueTask<ValiMapResult<CreateCustomer>> InvalidCountry_CompletedSync() =>
        await _syncCompletingMapper.ValiMap(_invalidCountryDto, CancellationToken.None);

    [Benchmark]
    public async ValueTask<ValiMapResult<CreateCustomer>> ValidCustomer_WithYield() =>
        await _yieldingMapper.ValiMap(_validDto, CancellationToken.None);

    public class CreateCustomerDto
    {
        public string Name { get; set; } = null!;
        public int Age { get; set; }
        public CustomerAddressDto Address { get; set; } = null!;
    }

    public class CustomerAddressDto
    {
        public string Street { get; set; } = null!;
        public string City { get; set; } = null!;
        public string Country { get; set; } = null!;
    }

    public record CreateCustomer
    {
        public required string Name { get; init; }
        public required int Age { get; init; }
        public required CustomerAddress Address { get; init; }
    }

    public record CustomerAddress
    {
        public required string Street { get; init; }
        public required string City { get; init; }
        public required string Country { get; init; }
    }

    public interface ICountryService
    {
        Task<bool> IsValidCountryAsync(string country, CancellationToken cancellationToken);
    }

    private sealed class SyncCountryService(params string[] validCountries) : ICountryService
    {
        private readonly HashSet<string> _validCountries = new(validCountries, StringComparer.OrdinalIgnoreCase);

        public async Task<bool> IsValidCountryAsync(string country, CancellationToken cancellationToken) =>
            _validCountries.Contains(country);
    }

    private sealed class YieldingCountryService(params string[] validCountries) : ICountryService
    {
        private readonly HashSet<string> _validCountries = new(validCountries, StringComparer.OrdinalIgnoreCase);

        public async Task<bool> IsValidCountryAsync(string country, CancellationToken cancellationToken)
        {
            await Task.Yield();
            return _validCountries.Contains(country);
        }
    }

    public sealed class CreateCustomerValiMapper(ICountryService countryService) : IValiMapper<CreateCustomerDto, CreateCustomer>
    {
        public ValueTask<ValiMapResult<CreateCustomer>> ValiMap(CreateCustomerDto dto, CancellationToken cancellationToken) =>
            from name in dto.Name.NotNull().NotEmpty()
            from age in dto.Age.Positive()
            from address in dto.Address.NotNull().ValiMap(address =>
                from street in address.Street.NotNull().NotEmpty()
                from city in address.City.NotNull().NotEmpty()
                from country in address.Country.NotNull().NotEmpty().Must(countryService.IsValidCountryAsync, cancellationToken)
                select new CustomerAddress
                {
                    Street = street,
                    City = city,
                    Country = country,
                }
            )
            select new CreateCustomer
            {
                Name = name,
                Age = age,
                Address = address,
            };
    }
}
