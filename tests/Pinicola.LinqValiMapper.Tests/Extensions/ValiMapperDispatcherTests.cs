using AwesomeAssertions;
using Pinicola.LinqValiMapper.Extensions;
using Pinicola.LinqValiMapper.Model;
using Pinicola.LinqValiMapper.TestUtils.AwesomeExtensions;

namespace Pinicola.LinqValiMapper.Tests.Extensions;

[TestFixture]
public class ValiMapperDispatcherTests
{
    public record InputDto(string Name);
    public record OutputModel(string Name);

    private sealed class SampleMapper : IValiMapper<InputDto, OutputModel>
    {
        public ValueTask<ValiMapResult<OutputModel>> ValiMap(InputDto source, CancellationToken cancellationToken) =>
            from name in source.Name.NotEmpty()
            select new OutputModel(name);
    }

    private sealed class UpperStrategy : IValiMapperStrategy<string, string, OutputModel>
    {
        public bool CanHandle(string discriminator) => discriminator == "UPPER";

        public ValueTask<ValiMapResult<OutputModel>> ValiMap(string source, CancellationToken cancellationToken) =>
            from s in source.NotEmpty()
            select new OutputModel(s.ToUpperInvariant());
    }

    private sealed class DictionaryServiceProvider(IReadOnlyDictionary<Type, object> services) : IServiceProvider
    {
        public object? GetService(Type serviceType) =>
            services.GetValueOrDefault(serviceType);
    }

    [Test]
    public async Task Dispatcher_ResolvesRegisteredMapperAndStrategyAndHandlesNullInputs()
    {
        // Arrange
        var resolver = new ValiMapperStrategyResolver<string, string, OutputModel>([new UpperStrategy()]);
        var provider = new DictionaryServiceProvider(new Dictionary<Type, object>
        {
            [typeof(IValiMapper<InputDto, OutputModel>)] = new SampleMapper(),
            [typeof(IValiMapperStrategyResolver<string, string, OutputModel>)] = resolver,
        });
        var sut = new ValiMapperDispatcher(provider);

        // Act
        var valid = await sut.ValiMap<InputDto, OutputModel>(new InputDto("Alice"), CancellationToken.None);
        var nullInput = await sut.ValiMap<InputDto, OutputModel>(null!, CancellationToken.None);
        var validStrategy = await sut.ValiMap<string, string, OutputModel>("UPPER", "bob", CancellationToken.None);
        var nullStrategyInput = await sut.ValiMap<string, string, OutputModel>("UPPER", null!, CancellationToken.None);

        // Assert
        valid.Should().BeValid().Which.Should().Be(new OutputModel("Alice"));
        nullInput.Should().HaveErrorFor("", "Value cannot be null.");
        validStrategy.Should().BeValid().Which.Should().Be(new OutputModel("BOB"));
        nullStrategyInput.Should().HaveErrorFor("", "Value cannot be null.");
    }

    [Test]
    public async Task Dispatcher_WhenMapperOrStrategyResolverNotRegistered_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new ValiMapperDispatcher(new DictionaryServiceProvider(new Dictionary<Type, object>()));

        // Act
        var actMapper = async () => await sut.ValiMap<InputDto, OutputModel>(new InputDto("Alice"), CancellationToken.None);
        var actStrategy = async () => await sut.ValiMap<string, string, OutputModel>("UPPER", "bob", CancellationToken.None);

        // Assert
        await actMapper.Should().ThrowAsync<InvalidOperationException>();
        await actStrategy.Should().ThrowAsync<InvalidOperationException>();
    }
}
