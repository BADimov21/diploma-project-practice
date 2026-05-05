namespace HireMe.Tests.Unit;

/// <summary>
/// Groups tests that mutate process environment variables and must not run in parallel.
/// </summary>
[CollectionDefinition("EnvironmentDependentTests", DisableParallelization = true)]
public class EnvironmentDependentTestsCollection
{
}
