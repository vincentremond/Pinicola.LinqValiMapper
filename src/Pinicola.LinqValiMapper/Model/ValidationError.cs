namespace Pinicola.LinqValiMapper.Model;

public record ValidationError(string PropertyPath, string ErrorMessage, string? ErrorCode = null);
