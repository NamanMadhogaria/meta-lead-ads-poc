namespace MetaLeadAdsPoc.Models;

public sealed record TestLeadRequest(
    string Name,
    string Email,
    string? Phone,
    string? Id = null);
