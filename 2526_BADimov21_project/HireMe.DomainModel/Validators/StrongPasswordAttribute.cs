using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace HireMe.DomainModel.Validators;

/// <summary>
/// Validates that a password contains at least one uppercase letter, one lowercase letter,
/// one digit, and one special character, with a minimum length of 8 characters.
/// </summary>
public class StrongPasswordAttribute : ValidationAttribute
{
    private const int MinimumLength = 8;
    
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null || string.IsNullOrWhiteSpace(value.ToString()))
        {
            return ValidationResult.Success; // Let [Required] handle empty values
        }

        string password = value.ToString()!;

        if (password.Length < MinimumLength)
        {
            return new ValidationResult($"Паролата трябва да е поне {MinimumLength} символа.");
        }

        if (!Regex.IsMatch(password, @"[A-Z]"))
        {
            return new ValidationResult("Паролата трябва да съдържа поне една главна буква (A-Z).");
        }

        if (!Regex.IsMatch(password, @"[a-z]"))
        {
            return new ValidationResult("Паролата трябва да съдържа поне една малка буква (a-z).");
        }

        if (!Regex.IsMatch(password, @"[0-9]"))
        {
            return new ValidationResult("Паролата трябва да съдържа поне една цифра (0-9).");
        }

        if (!Regex.IsMatch(password, @"[^a-zA-Z0-9]"))
        {
            return new ValidationResult("Паролата трябва да съдържа поне един специален символ (!@#$%^&*...).");
        }

        return ValidationResult.Success;
    }
}
