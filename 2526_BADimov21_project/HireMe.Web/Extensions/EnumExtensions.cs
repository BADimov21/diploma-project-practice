using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace HireMe.Web.Extensions;

/// <summary>
/// Helper methods for working with enum display names.
/// </summary>
public static class EnumExtensions
{
    public static string GetDisplayName(this Enum value)
    {
        // Prefer DisplayAttribute when present so UI labels stay localized without hardcoded strings.
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        var displayAttribute = member?.GetCustomAttribute<DisplayAttribute>();
        return displayAttribute?.GetName() ?? value.ToString();
    }

    public static bool TryParseByDisplayName<TEnum>(this string? value, out TEnum result)
        where TEnum : struct, Enum
    {
        result = default;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        foreach (var enumValue in Enum.GetValues<TEnum>())
        {
            // Accept both raw enum names and Display names to keep binding tolerant.
            if (string.Equals(enumValue.ToString(), value, StringComparison.OrdinalIgnoreCase))
            {
                result = enumValue;
                return true;
            }

            var member = typeof(TEnum).GetMember(enumValue.ToString()).FirstOrDefault();
            var displayAttribute = member?.GetCustomAttribute<DisplayAttribute>();
            if (string.Equals(displayAttribute?.GetName(), value, StringComparison.OrdinalIgnoreCase))
            {
                result = enumValue;
                return true;
            }
        }

        return false;
    }
}