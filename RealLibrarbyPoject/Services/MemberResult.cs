using RealLibrarbyPoject.Models;

namespace RealLibrarbyPoject.Services;

public record MemberResult(
    ResultStatus Status,
    string? Code = null,
    string? Message = null,
    MemberResponse? Member = null,
    IReadOnlyDictionary<string, string>? Errors = null);