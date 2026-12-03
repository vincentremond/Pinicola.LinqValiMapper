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

    private sealed class DictionaryServiceProvider(IReadOnlyDictionary<Type, object> services) : IServiceProvider
    {
        public object? GetService(Type serviceType) =>
            services.GetValueOrDefault(serviceType);
    }

    [Test]
    public async Task Dispatcher_ResolvesRegisteredMapperAndHandlesNullInput()
    {
        // Arrange
        var provider = new DictionaryServiceProvider(new Dictionary<Type, object>
        {
            [typeof(IValiMapper<InputDto, OutputModel>)] = new SampleMapper(),
        });
        var sut = new ValiMapperDispatcher(provider);

        // Act
        var valid = await sut.ValiMap<InputDto, OutputModel>(new InputDto("Alice"), CancellationToken.None);
        var nullInput = await sut.ValiMap<InputDto, OutputModel>(null!, CancellationToken.None);

        // Assert
        valid.Should().BeValid().Which.Should().Be(new OutputModel("Alice"));
        nullInput.Should().HaveErrorFor("", "Value cannot be null.");
    }

    [Test]
    public async Task Dispatcher_WhenMapperNotRegistered_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new ValiMapperDispatcher(new DictionaryServiceProvider(new Dictionary<Type, object>()));

        // Act
        var act = async () => await sut.ValiMap<InputDto, OutputModel>(new InputDto("Alice"), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}
