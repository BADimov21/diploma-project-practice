using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace HireMe.DomainModel.Validators;

/// <summary>
/// Validates phone numbers in international format.
/// Accepts formats like: +359888123456, +1-555-123-4567, (123) 456-7890, etc.
/// </summary>
public class PhoneNumberAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null || string.IsNullOrWhiteSpace(value.ToString()))
        {
            return ValidationResult.Success; // Optional field
        }

        string phoneNumber = value.ToString()!.Trim();

        // Remove common separators for validation
        string digitsOnly = Regex.Replace(phoneNumber, @"[\s\-\(\)\.]", "");

        // Must start with + for international format or be 10+ digits
        if (phoneNumber.StartsWith("+"))
        {
            // International format: +[country code][number]
            // Remove the + and check if remaining are digits
            if (!Regex.IsMatch(digitsOnly.TrimStart('+'), @"^\d{10,15}$"))
            {
                return new ValidationResult("Телефонният номер трябва да съдържа 10-15 цифри след кода на държавата (+).");
            }
        }
        else
        {
            // Local format: must be 10 digits minimum
            if (!Regex.IsMatch(digitsOnly, @"^\d{10,15}$"))
            {
                return new ValidationResult("Телефонният номер трябва да съдържа 10-15 цифри. За най-добър резултат използвайте международен формат (+XXX).");
            }
        }

        // Valid format check (allows various separators)
        if (!Regex.IsMatch(phoneNumber, @"^[\+]?[(]?[0-9]{1,4}[)]?[\s\-\.]?[(]?[0-9]{1,4}[)]?[\s\-\.]?[0-9]{1,4}[\s\-\.]?[0-9]{1,9}$"))
        {
            return new ValidationResult("Невалиден формат на телефонен номер. Примери: +359888123456, +1-555-123-4567, (555) 123-4567");
        }

        return ValidationResult.Success;
    }
}
