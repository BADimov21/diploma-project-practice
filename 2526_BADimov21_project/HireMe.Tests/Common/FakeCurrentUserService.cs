using HireMe.Infrastructure.Contracts;
using HireMe.Persistence.Data.Entities;

namespace HireMe.Tests.Common;

internal sealed class FakeCurrentUserService : ICurrentUserService
{
    public int? UserId { get; init; }
    public string? Email { get; init; }
    public string? FullName { get; init; }
    public bool IsAuthenticated { get; init; } = true;

    public bool IsInRole(string role) => true;

    public Task<ApplicationUser?> GetUserAsync() => Task.FromResult<ApplicationUser?>(null);
}
