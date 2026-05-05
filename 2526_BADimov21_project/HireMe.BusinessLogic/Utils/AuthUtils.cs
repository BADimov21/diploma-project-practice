using HireMe.DomainModel.DTOs.ResponseDTOs.Auth;
using HireMe.Persistence.Data.Entities;
using Microsoft.AspNetCore.Identity;

namespace HireMe.BusinessLogic.Services;

public partial class AuthService
{
    private async Task<UserInfoResponse> GetUserInfoAsync(ApplicationUser user)
    {
        // Materialize the user's roles once so the response DTO stays self-contained.
        var roles = await _userManager.GetRolesAsync(user);

        return new UserInfoResponse
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            Roles = roles.ToList(),
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt
        };
    }

    private static string TranslateIdentityError(IdentityError error)
    {
        // Map Identity's internal codes to user-facing messages in the app's language.
        return error.Code switch
        {
            "DuplicateUserName" => "Потребител с това потребителско име вече съществува.",
            "DuplicateEmail" => "Потребител с този имейл вече съществува.",
            "InvalidEmail" => "Невалиден имейл адрес.",
            "InvalidUserName" => "Невалидно потребителско име.",
            "PasswordTooShort" => "Паролата е твърде кратка.",
            "PasswordRequiresNonAlphanumeric" => "Паролата трябва да съдържа поне един специален символ.",
            "PasswordRequiresDigit" => "Паролата трябва да съдържа поне една цифра.",
            "PasswordRequiresLower" => "Паролата трябва да съдържа поне една малка буква.",
            "PasswordRequiresUpper" => "Паролата трябва да съдържа поне една главна буква.",
            "PasswordMismatch" => "Текущата парола е невалидна.",
            _ => error.Description
        };
    }
}
