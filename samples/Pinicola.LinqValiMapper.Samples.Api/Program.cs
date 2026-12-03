using Pinicola.LinqValiMapper.DependencyInjection;
using Pinicola.LinqValiMapper.Samples.Api.Endpoints;
using Pinicola.LinqValiMapper.Samples.Api.Services;
using Pinicola.LinqValiMapper.Samples.Api.ValiMappers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
{
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});

builder.Services.AddSingleton<ICountryService>(new FakeCountryService("France", "Krakozhia"));
builder.Services.AddValiMappersFromAssemblyContaining<CreateCustomerValiMapper>();

var app = builder.Build();

app.MapControllers();
app.MapCheckoutsEndpoints();

app.Run();

public partial class Program;
