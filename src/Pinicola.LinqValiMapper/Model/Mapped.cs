namespace Pinicola.LinqValiMapper.Model;

public record Mapped<T>(T Value, string PropertyPath = "");
