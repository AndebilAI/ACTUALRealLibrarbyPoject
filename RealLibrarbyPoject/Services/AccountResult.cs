namespace RealLibrarbyPoject.Services;

public record AccountResult(
    ResultStatus Status,
    string? Code = null,
    string? Message = null,
    IReadOnlyDictionary<string, string>? Errors = null);