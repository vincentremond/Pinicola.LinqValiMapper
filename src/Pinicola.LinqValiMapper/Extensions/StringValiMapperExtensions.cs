using Pinicola.LinqValiMapper.Model;

namespace Pinicola.LinqValiMapper.Extensions;

public static class StringValiMapperExtensions
{
    extension(ValueTask<ValiMapResult<string>> value)
    {
        public async ValueTask<ValiMapResult<string>> NotEmpty() =>
            await value.Must(s => s.Length > 0, "Value cannot be empty.");
    }
}
