namespace MetaLeadAdsPoc.Models;

public sealed record Lead(
    string Id,
    string Name,
    string Email,
    string? Phone,
    DateTimeOffset CreatedAt,
    string Source,
    string? PageId = null,
    string? FormId = null);
