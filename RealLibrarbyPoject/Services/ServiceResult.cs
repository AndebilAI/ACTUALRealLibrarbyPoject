using RealLibrarbyPoject.Models;

namespace RealLibrarbyPoject.Services;

public enum ResultStatus { Ok, Created, Invalid, NotFound, Conflict }

public record ServiceResult(
    ResultStatus Status,
    string? Code = null,
    string? Message = null,
    BookResponse? Book = null,
    IReadOnlyDictionary<string, string>? Errors = null,
    PagedBooks? Page = null,
    int? QueuePosition = null,
    string? Warning = null,
    WaitingMember? NextWaiting = null,
    LoanItem? Loan = null);
