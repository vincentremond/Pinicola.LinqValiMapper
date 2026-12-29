namespace Pinicola.LinqValiMapper.Model;

public union ValiMapResult<TOut>(Mapped<TOut>, Failed);

public static class ValiMapResult
{
    public static async ValueTask<ValiMapResult<TOut>> Mapped<TOut>(TOut value, string propertyPath = "") =>
        new Mapped<TOut>(value, propertyPath);

    public static async ValueTask<ValiMapResult<TOut>> Failed<TOut>(
        string propertyPath,
        string errorMessage,
        string? errorCode = null
    ) =>
        new Failed(propertyPath, errorMessage, errorCode);

    public static async ValueTask<ValiMapResult<TOut>> Failed<TOut>(Failed failed) =>
        failed;
}
