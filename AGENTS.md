# AGENTS.md

Guidance for AI coding agents working on `Pinicola.LinqValiMapper`.

## Project Goal & Core Philosophy

`Pinicola.LinqValiMapper` lets consumers declare an untrusted input type (e.g. an API DTO class) and map + validate it into a valid domain type (e.g. an immutable record or value object) using C# LINQ query expressions.

When making changes, **keep changes minimal**, ask clarifying questions whenever design direction is ambiguous, and strictly preserve these architectural invariants:

1. **No `ValidatorContext` or Base-Class Ceremony**:
   - Mappers are plain, DI-friendly classes implementing `IValiMapper<in TIn, TOut>` (or `IValiMapperStrategy<in TDiscriminator, in TIn, TOut>`).
   - **Never** introduce mandatory base classes (like `AbstractValidator`) or pass context objects down through mapper constructors.
2. **Not-Null by Default, Explicit `.MayBeNull()` Opt-In**:
   - Reference types, `Nullable<T>`, and collection elements reject `null` automatically — including bare properties in LINQ `from` clauses (`from lastName in dto.LastName`) and rule entry points (`dto.Name.NotEmpty()`, `dto.Address.ValiMap(...)`).
   - Nullable domain properties opt in explicitly via `.MayBeNull()`. Do not require users to write `.NotNull()` before other rules.
3. **Bottom-Up Property Paths**:
   - Entry-point extensions capture the caller expression via `[CallerArgumentExpression]` and normalize it with `PropertyPathHelper.FromExpression` (`"dto.FirstName"` -> `"FirstName"`, bare lambda parameter `"tag"` -> `""`).
   - `Mapped<T>` carries `PropertyPath` forward within a single property chain; `.ValiMap(...)` and `.ValiMapEach(...)` prefix inner `Failed` errors bottom-up (`"Address.ZipCode"`, `"Lines[1].Sku"`).
4. **Error Accumulation Across `from` Clauses and Collections**:
   - `SelectMany` and `ValiMapEach` accumulate all `ValidationError` items instead of short-circuiting on the first failure.
   - `Failed.PartialValue` preserves already-validated range variables across `SelectMany` steps so dependent rules (e.g. `ZipCode` depending on a valid `Country`) still execute and report errors when unrelated earlier properties failed, while safely skipping dependent rules when their prerequisite itself failed.

---

## Language, Runtime & Coding Conventions

- **Target Framework & Language**: `.NET 11` (`net11.0`) with **C# 15** features:
  - `ValiMapResult<TOut>` is a C# 15 `union`: `public union ValiMapResult<TOut>(Mapped<TOut>, Failed);` (value type). Prefer exhaustive `switch` expressions on `Mapped<T>` and `Failed`.
  - Extension methods use C# 14 `extension(...)` blocks grouped by target type in `src/Pinicola.LinqValiMapper/Extensions/`.
- **Unified `ValueTask` + Runtime-Async (`runtime-async=on`)**:
  - `Directory.Build.props` enables `<Features Condition="'$(UseRuntimeAsync)' != 'false'">$(Features);runtime-async=on</Features>` across all projects.
  - Pipeline methods return `ValueTask<ValiMapResult<T>>` and are written with `async` directly (returning `Mapped<T>` / `Failed` union cases without manual `new ValueTask<...>(...)` or `Task.FromResult(...)` wrappers) so the compiler emits `[MethodImpl(MethodImplOptions.Async)]`.
  - Do **not** add `.ConfigureAwait(false)` on internal awaits.
  - When providing both `Task<bool>` and `ValueTask<bool>` delegate overloads (e.g. `Must`), mark the `ValueTask<bool>` overload with `[OverloadResolutionPriority(1)]` so async lambdas resolve unambiguously.
- **Explicit `CancellationToken`**:
  - Do **not** add `= default` to `CancellationToken` parameters on interfaces (`IValiMapper`, `IValiMapperStrategyResolver`) or `CancellationToken`-accepting extension overloads. Provide separate overloads without `CancellationToken` for non-cancellable lambdas.
- **MSBuild & Packages**:
  - Shared build properties belong in `Directory.Build.props`.
  - NuGet package versions are managed centrally in `Directory.Packages.props`.
  - Maintain CRLF line endings (`\r\n`) without UTF-8 BOM.

---

## Repository Structure

- `src/Pinicola.LinqValiMapper/` — Core dependency-free library (`IValiMapper`, strategy/dispatcher/polymorphic mappers, `Model/`, `Extensions/`).
- `src/Pinicola.LinqValiMapper.AspNetCore/` — Manual ASP.NET Core validation helpers for Minimal APIs (`ToValidationProblem`, `ToResult`) and MVC `ModelStateDictionary` (`AddToModelState`, `TryGetMapped`).
- `src/Pinicola.LinqValiMapper.DependencyInjection/` — `IServiceCollection` assembly-scanning extensions (`AddValiMappersFromAssemblyContaining<T>()`).
- `samples/Pinicola.LinqValiMapper.Samples.Api/` — Reference ASP.NET Core Web API sample (`Domain/`, `Dto/`, `Services/`, `ValiMappers/`, `CustomersController`, and `OrdersController`).
- `tests/Pinicola.LinqValiMapper.TestUtils/` — Shared `AwesomeAssertions` helpers (`ValiMapResultAssertions` in `Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions`).
- `tests/Pinicola.LinqValiMapper.Tests/` — Self-contained NUnit + `AwesomeAssertions` unit test suite for core library features (`Extensions/`).
- `tests/Pinicola.LinqValiMapper.Coverage.Tests/` — Automated `XPlat Code Coverage` verification ensuring `Pinicola.LinqValiMapper.Tests` maintains >= 95% line coverage on `Pinicola.LinqValiMapper`.
- `tests/Pinicola.LinqValiMapper.AspNetCore.Tests/` — Self-contained unit and pipeline tests for `Pinicola.LinqValiMapper.AspNetCore`.
- `tests/Pinicola.LinqValiMapper.DependencyInjection.Tests/` — Self-contained unit tests for `Pinicola.LinqValiMapper.DependencyInjection`.
- `tests/Pinicola.LinqValiMapper.Samples.Api.Tests/` — End-to-end mapper and `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory<Program>`) integration tests for `Pinicola.LinqValiMapper.Samples.Api`.
- `tests/Pinicola.LinqValiMapper.Benchmarks/` — BenchmarkDotNet suite comparing `CompilerAsync` (`/p:UseRuntimeAsync=false`) vs `RuntimeAsync` (`/p:UseRuntimeAsync=true`) with `MemoryDiagnoser`.

---

## Common Commands

```powershell
# Build all projects
dotnet build

# Run unit tests
dotnet test

# Quick benchmark verification
dotnet run -c Release --project tests/Pinicola.LinqValiMapper.Benchmarks -- --short
```

## Testing Conventions

- Framework: **NUnit 4** (`[TestFixture]`, `[Test]`, `[TestCase(...)]`) + **AwesomeAssertions**.
- Naming: `<Scenario>_<ExpectedOutcome>` (e.g. `NullAddress_ReturnsFailed`, `ValidCustomer_ReturnsMappedCustomer`).
- Isolation: Each unit test project (`Tests`, `AspNetCore.Tests`, `DependencyInjection.Tests`, `Benchmarks`) defines its own local test DTOs/domain models/mappers and must **not** reference sample projects.
- Result assertions: use `actual.Should().BeValid(out var result)` and `actual.Should().BeFailed(out var failed)` from `Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions`, asserting both `PropertyPath` and `ErrorMessage` on `failed.Errors`.
