namespace Web.Contracts;

public sealed record ApiResult(bool Ok, string? Message = null, Dictionary<string, string[]>? Errors = null);

public sealed record ValidationProblemResponse(string? Title, Dictionary<string, string[]>? Errors);