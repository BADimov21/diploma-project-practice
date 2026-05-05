using System.Reflection;

namespace HireMe.Tests.Unit;

/// <summary>
/// Reflection-driven tests that exercise DTO and filter auto-properties in DomainModel.
/// </summary>
public class DomainModelReflectionCoverageTests
{
    [Fact]
    public void DomainModel_DtosAndFilters_ShouldSupportPropertyRoundtrip()
    {
        var assembly = typeof(HireMe.DomainModel.Base.IFilter).Assembly;

        var types = assembly
            .GetTypes()
            .Where(t =>
                t.IsClass &&
                !t.IsAbstract &&
                !t.ContainsGenericParameters &&
                t.Namespace is not null &&
                (t.Namespace.StartsWith("HireMe.DomainModel.DTOs", StringComparison.Ordinal) ||
                 t.Namespace.StartsWith("HireMe.DomainModel.Filters", StringComparison.Ordinal)))
            .ToList();

        Assert.NotEmpty(types);

        foreach (var type in types)
        {
            var instance = Activator.CreateInstance(type);
            Assert.NotNull(instance);

            var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0)
                .ToList();

            foreach (var prop in props)
            {
                var sample = CreateSampleValue(prop.PropertyType);
                if (sample is null && prop.PropertyType.IsValueType && Nullable.GetUnderlyingType(prop.PropertyType) is null)
                {
                    continue;
                }

                prop.SetValue(instance, sample);
                var value = prop.GetValue(instance);

                if (sample is not null)
                {
                    Assert.NotNull(value);
                }
            }
        }
    }

    private static object? CreateSampleValue(Type type)
    {
        var nullable = Nullable.GetUnderlyingType(type);
        if (nullable is not null)
        {
            return CreateSampleValue(nullable);
        }

        if (type == typeof(string)) return "sample";
        if (type == typeof(int)) return 1;
        if (type == typeof(long)) return 1L;
        if (type == typeof(short)) return (short)1;
        if (type == typeof(byte)) return (byte)1;
        if (type == typeof(bool)) return true;
        if (type == typeof(double)) return 1.25d;
        if (type == typeof(float)) return 1.25f;
        if (type == typeof(decimal)) return 1.25m;
        if (type == typeof(DateTime)) return DateTime.UtcNow;
        if (type == typeof(DateTimeOffset)) return DateTimeOffset.UtcNow;
        if (type == typeof(Guid)) return Guid.NewGuid();
        if (type == typeof(byte[])) return new byte[] { 1, 2, 3 };

        if (type.IsEnum)
        {
            var values = Enum.GetValues(type);
            return values.Length > 0 ? values.GetValue(0) : Activator.CreateInstance(type);
        }

        if (type.IsArray)
        {
            var elementType = type.GetElementType() ?? typeof(object);
            var array = Array.CreateInstance(elementType, 1);
            var item = CreateSampleValue(elementType);
            if (item is not null)
            {
                array.SetValue(item, 0);
            }
            return array;
        }

        if (type.IsGenericType)
        {
            var genericDef = type.GetGenericTypeDefinition();
            var args = type.GetGenericArguments();

            if (genericDef == typeof(List<>))
            {
                var list = Activator.CreateInstance(type);
                var add = type.GetMethod("Add");
                var item = CreateSampleValue(args[0]);
                if (list is not null && add is not null && item is not null)
                {
                    add.Invoke(list, new[] { item });
                }
                return list;
            }

            if (genericDef == typeof(Dictionary<,>))
            {
                var dict = Activator.CreateInstance(type);
                var add = type.GetMethod("Add", args);
                var key = CreateSampleValue(args[0]);
                var value = CreateSampleValue(args[1]);
                if (dict is not null && add is not null && key is not null && value is not null)
                {
                    add.Invoke(dict, new[] { key, value });
                }
                return dict;
            }
        }

        if (type.IsClass && type.GetConstructor(Type.EmptyTypes) is not null)
        {
            return Activator.CreateInstance(type);
        }

        return null;
    }
}
