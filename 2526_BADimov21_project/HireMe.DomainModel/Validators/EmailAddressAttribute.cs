using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace HireMe.DomainModel.Validators;

/// <summary>
/// Validates email addresses with proper format including @ and domain with extension.
/// Ensures the email contains @ symbol and at least one dot after it (e.g., user@example.com).
/// </summary>
public class EmailAddressAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null || string.IsNullOrWhiteSpace(value.ToString()))
        {
            return ValidationResult.Success; // Let [Required] handle empty values
        }

        string email = value.ToString()!.Trim();

        // Basic format check: must contain @ symbol
        if (!email.Contains("@"))
        {
            return new ValidationResult("Имейл адресът трябва да съдържа символ @.");
        }

        // Split by @ to check domain part
        var parts = email.Split('@');
        
        // Must have exactly one @ symbol
        if (parts.Length != 2)
        {
            return new ValidationResult("Имейл адресът трябва да съдържа точно един символ @.");
        }

        string localPart = parts[0];
        string domainPart = parts[1];

        // Local part (before @) must not be empty
        if (string.IsNullOrWhiteSpace(localPart))
        {
            return new ValidationResult("Имейл адресът трябва да има потребителско име преди символа @.");
        }

        // Domain part (after @) must contain at least one dot
        if (!domainPart.Contains("."))
        {
            return new ValidationResult("Домейнът на имейла трябва да съдържа точка (напр. example.com).");
        }

        // Domain must have text before and after the dot
        var domainParts = domainPart.Split('.');
        if (domainParts.Length < 2 || domainParts.Any(part => string.IsNullOrWhiteSpace(part)))
        {
            return new ValidationResult("Домейнът на имейла трябва да е във валиден формат (напр. example.com).");
        }

        // Comprehensive email validation regex
        // Matches: username@domain.extension
        var emailRegex = @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$";
        
        if (!Regex.IsMatch(email, emailRegex))
        {
            return new ValidationResult("Невалиден формат на имейл адрес. Използвайте формат: username@domain.com");
        }

        return ValidationResult.Success;
    }
}
