# Pinicola.LinqValiMapper

[![Pinicola.LinqValiMapper](https://img.shields.io/nuget/vpre/Pinicola.LinqValiMapper?label=Pinicola.LinqValiMapper&logo=nuget)](https://www.nuget.org/packages/Pinicola.LinqValiMapper)
[![Pinicola.LinqValiMapper.AspNetCore](https://img.shields.io/nuget/vpre/Pinicola.LinqValiMapper.AspNetCore?label=Pinicola.LinqValiMapper.AspNetCore&logo=nuget)](https://www.nuget.org/packages/Pinicola.LinqValiMapper.AspNetCore)
[![Pinicola.LinqValiMapper.DependencyInjection](https://img.shields.io/nuget/vpre/Pinicola.LinqValiMapper.DependencyInjection?label=Pinicola.LinqValiMapper.DependencyInjection&logo=nuget)](https://www.nuget.org/packages/Pinicola.LinqValiMapper.DependencyInjection)

`Pinicola.LinqValiMapper` is a lightweight .NET 11 / C# 15 library for **validating and mapping** untrusted inputs (such as API request DTOs) into valid domain models (such as
immutable records and value objects) using declarative C# LINQ query syntax.

Instead of validating an invalid-by-construction DTO in place, `LinqValiMapper` parses and maps it into a strongly-typed `ValiMapResult<TOut>` union (`Mapped<TOut>` or `Failed`)
while accumulating all validation errors and property paths automatically.

---

## Key Features

- **Validate & map in one expression**: Project DTOs into domain records, enums, and value objects directly inside standard C# `from ... select ...` queries.
- **Not-null by default**: Reference types, `Nullable<T>`, and collection elements reject `null` automatically — even bare properties like `from lastName in dto.LastName`. Opt into
  optional fields explicitly with `.MayBeNull()`.
- **Full error accumulation**: Evaluates all independent `from` clauses and collection items, returning every failed `ValidationError(PropertyPath, ErrorMessage)` in declaration
  order rather than stopping at the first error.
- **Zero context plumbing**: Captures property names via `[CallerArgumentExpression]` and prefixes nested paths (`Address.ZipCode`, `Lines[1].Sku`) bottom-up — mappers are plain
  DI-friendly classes implementing `IValiMapper<in TIn, TOut>` with no base class or `ValidatorContext` ceremony.
- **Unified async pipeline**: Built on `ValueTask<ValiMapResult<T>>` with **.NET 11 `runtime-async=on`** enabled by default, letting synchronous rules and async service checks
  compose seamlessly with minimal allocations.
- **Strategy support**: Built-in `IValiMapperStrategy<TDiscriminator, TIn, TOut>` and `ValiMapperStrategyResolver<...>` for discriminator-driven validation (e.g. country-specific
  postal code rules).

---

## Quick Start

### 1. Declare DTOs and Domain Models

```csharp
public class CreateCustomerDto
{
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string? Nickname { get; set; }
    public int Age { get; set; }
    public CustomerAddressDto Address { get; set; } = null!;
}

public class CustomerAddressDto
{
    public string Street { get; set; } = null!;
    public string City { get; set; } = null!;
    public string Country { get; set; } = null!;
    public string ZipCode { get; set; } = null!;
}

public enum CountryCode { Krakozhia, France }
public record ZipCode(string Value);

public record CustomerAddress
{
    public required string Street { get; init; }
    public required string City { get; init; }
    public required CountryCode Country { get; init; }
    public required ZipCode ZipCode { get; init; }
}

public record CreateCustomer
{
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required string? Nickname { get; init; }
    public required int Age { get; init; }
    public required CustomerAddress Address { get; init; }
}
```

### 2. Write a Mapper (`IValiMapper<TIn, TOut>`)

```csharp
using Pinicola.LinqValiMapper;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;

public class CreateCustomerValiMapper(
    ICountryService countryService,
    IValiMapperStrategyResolver<CountryCode, string, ZipCode> zipCodeStrategy
) : IValiMapper<CreateCustomerDto, CreateCustomer>
{
    public ValueTask<ValiMapResult<CreateCustomer>> ValiMap(
        CreateCustomerDto dto,
        CancellationToken cancellationToken
    ) =>
        from firstName in dto.FirstName.NotEmpty()
        from lastName in dto.LastName
        from nickname in dto.Nickname.MayBeNull()
        from age in dto.Age.Positive()
        from address in dto.Address.ValiMap(address =>
            from street in address.Street.NotEmpty()
            from city in address.City.NotEmpty()
            from country in address.Country
                .NotEmpty()
                .Must(countryService.IsValidCountryAsync, cancellationToken)
                .ToEnum<CountryCode>()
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
```

### 3. Consume the `ValiMapResult<TOut>` Union

`ValiMapResult<TOut>` is a C# 15 `union` of `Mapped<TOut>` and `Failed`:

```csharp
ValiMapResult<CreateCustomer> result = await mapper.ValiMap(dto, cancellationToken);

switch (result)
{
    case Mapped<CreateCustomer> { Value: var customer }:
        // Use valid domain object
        break;

    case Failed { Errors: var errors }:
        // Inspect ValidationError(PropertyPath, ErrorMessage), e.g.:
        // - ("FirstName", "Value cannot be empty.")
        // - ("Address.ZipCode", "Invalid French zip code.")
        break;
}
```

---

## Validation & Mapping Reference

| Category             | Usage                                                | Behavior                                                                                                    |
|:---------------------|:-----------------------------------------------------|:------------------------------------------------------------------------------------------------------------|
| **Implicit NotNull** | `from x in dto.Property`                             | Fails if `null` (`string`, reference types, or `Nullable<T>`); unwraps `T?` to `T`.                         |
| **Optional Values**  | `dto.Nickname.MayBeNull()`                           | Explicitly allows `null` (`ValiMapResult<T?>`).                                                             |
| **Explicit NotNull** | `dto.Property.NotNull()`                             | Standalone non-null check for reference types and `Nullable<T>`.                                            |
| **Strings**          | `dto.Name.NotEmpty()`                                | Fails if `null` or `Length == 0`.                                                                           |
| **Enums**            | `dto.Country.ToEnum<CountryCode>(ignoreCase: false)` | Parses defined enum values; rejects `null`, unknown names, and undefined numeric strings.                   |
| **Integers**         | `dto.Age.Positive()`                                 | Fails if `null` (for `int?`) or `<= 0`.                                                                     |
| **Predicates**       | `.Must(predicate, [ct], [errorMessage])`             | Supports sync `Func<T, bool>` and async `Task<bool>` / `ValueTask<bool>` predicates.                        |
| **Nested Objects**   | `dto.Address.ValiMap(mapper, [ct])`                  | Accepts inline lambdas, delegates, or `IValiMapper<TIn, TOut>`; prefixes inner error paths (`Address.*`).   |
| **Strategies**       | `dto.ZipCode.ValiMap(strategyResolver, key, ct)`     | Dispatches to matching `IValiMapperStrategy<TDiscriminator, TIn, TOut>`.                                    |
| **Collections**      | `dto.Lines.NotEmpty().ValiMapEach(mapper, [ct])`     | Rejects `null` collection/items, maps into `ImmutableList<TOut>`, and indexes error paths (`Lines[0].Sku`). |

---

## ASP.NET Core Integration (`Pinicola.LinqValiMapper.AspNetCore`)

Following FluentValidation's manual validation pattern, inject `IValiMapper<TIn, TOut>` into your Minimal API endpoints or MVC controllers and map validation failures to standard
RFC problem details or `ModelState`:

### Minimal APIs

```csharp
app.MapPost("/customers", (
    CreateCustomerDto dto,
    IValiMapper<CreateCustomerDto, CreateCustomer> mapper,
    CancellationToken ct) =>
    mapper.ValiMap(dto, ct).ToResult(customer =>
        TypedResults.Created($"/customers/{customer.LastName}", customer)
    ));
```

### MVC Controllers

Disable MVC's implicit `[Required]` DataAnnotations on non-nullable DTO properties so `LinqValiMapper` handles nullability and accumulates all validation errors:

```csharp
builder.Services.AddControllers(options =>
{
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});
```

```csharp
[HttpPost]
public async Task<IActionResult> Create(CreateCustomerDto dto, CancellationToken ct)
{
    var result = await _mapper.ValiMap(dto, ct);
    if (!result.TryGetMapped(out var customer, ModelState))
    {
        return ValidationProblem(ModelState);
    }

    return Ok(customer);
}
```

---

## Building, Testing & Benchmarking

Requires **.NET 11 SDK** (`net11.0`).

```powershell
# Build solution
dotnet build

# Run unit tests
dotnet test

# Run BenchmarkDotNet suite (CompilerAsync vs RuntimeAsync)
dotnet run -c Release --project tests/Pinicola.LinqValiMapper.Benchmarks

# Quick benchmark run
dotnet run -c Release --project tests/Pinicola.LinqValiMapper.Benchmarks -- --short
```

---
