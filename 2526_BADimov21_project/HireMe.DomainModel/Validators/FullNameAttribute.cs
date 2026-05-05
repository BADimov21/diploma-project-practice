using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace HireMe.DomainModel.Validators;

/// <summary>
/// Validates that a full name contains only letters, spaces, hyphens, and apostrophes.
/// Must contain at least a first and last name (two words minimum).
/// </summary>
public class FullNameAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null || string.IsNullOrWhiteSpace(value.ToString()))
        {
            return ValidationResult.Success; // Let [Required] handle empty values
        }

        string fullName = value.ToString()!.Trim();

        // Allow only letters (Latin and Cyrillic), spaces, hyphens, and apostrophes
        if (!Regex.IsMatch(fullName, @"^[a-zA-Zа-яА-ЯёЁ\s\-']+$"))
        {
            return new ValidationResult("Пълното име може да съдържа само букви, интервали, дефиси и апострофи.");
        }

        // Must have at least two words (first and last name)
        var words = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length < 2)
        {
            return new ValidationResult("Моля, въведете име и фамилия.");
        }

        // Each word must be at least 2 characters
        if (words.Any(w => w.Length < 2))
        {
            return new ValidationResult("Всяка част на името трябва да е дълга поне 2 знака.");
        }

        return ValidationResult.Success;
    }
}
