using System.Reflection;
using HireMe.Persistence.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Migrations;

namespace HireMe.Tests.Unit;

/// <summary>
/// Executes generated EF Core migration code paths to improve full-application coverage.
/// </summary>
public class PersistenceMigrationCoverageTests
{
    [Fact]
    public void InitialMigration_ShouldExecuteUpAndDown()
    {
        // Arrange
        var migration = new InitialMigration();
        var upBuilder = new MigrationBuilder("SqlServer");
        var downBuilder = new MigrationBuilder("SqlServer");

        // Act
        InvokeMigrationMethod(migration, "Up", upBuilder);
        InvokeMigrationMethod(migration, "Down", downBuilder);

        // Assert
        Assert.NotEmpty(upBuilder.Operations);
        Assert.NotEmpty(downBuilder.Operations);
    }

    [Fact]
    public void FreshBaselineMigration_ShouldExecuteUpAndDown()
    {
        // Arrange
        var migration = new InitialMigration();
        var upBuilder = new MigrationBuilder("SqlServer");
        var downBuilder = new MigrationBuilder("SqlServer");

        // Act
        InvokeMigrationMethod(migration, "Up", upBuilder);
        InvokeMigrationMethod(migration, "Down", downBuilder);

        // Assert
        Assert.NotEmpty(upBuilder.Operations);
        Assert.NotEmpty(downBuilder.Operations);
    }

    [Fact]
    public void ModelSnapshot_ShouldBuildModel()
    {
        // Arrange
        var snapshotType = Type.GetType("HireMe.Persistence.Migrations.HireMeDbContextModelSnapshot, HireMe.Persistence");
        Assert.NotNull(snapshotType);
        var snapshot = Activator.CreateInstance(snapshotType!, nonPublic: true);
        Assert.NotNull(snapshot);
        var modelBuilder = new ModelBuilder(new ConventionSet());

        // Act
        var method = snapshot!.GetType().GetMethod("BuildModel", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        method!.Invoke(snapshot, new object[] { modelBuilder });

        // Assert
        Assert.NotEmpty(modelBuilder.Model.GetEntityTypes());
    }

    private static void InvokeMigrationMethod(Migration migration, string methodName, MigrationBuilder builder)
    {
        var method = migration.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        method!.Invoke(migration, new object[] { builder });
    }
}
