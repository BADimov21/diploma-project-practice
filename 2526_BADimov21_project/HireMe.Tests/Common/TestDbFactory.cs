using HireMe.Persistence.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace HireMe.Tests.Common;

internal static class TestDbFactory
{
    public static HireMeDbContext CreateInMemoryContext(string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<HireMeDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .Options;

        return new HireMeDbContext(options);
    }
}
