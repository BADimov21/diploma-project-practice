namespace HireMe.DomainModel.Base;

/// <summary>
/// Base class for all filters with pagination and free text search support.
/// Generic type T must implement IFilter interface.
/// </summary>
/// <typeparam name="T">The specific filter type</typeparam>
public class BaseFilter<T> where T : class, IFilter
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 1000; // Large default to get all results if not specified
    public string? FreeTextSearch { get; set; }
    public T? Filter { get; set; }
}