using eCommerce.Utilities.Enums;
using eCommerce.Utilities.Exceptions;

namespace eCommerce.Utilities
{
    public static class GenderConverter
    {
        public static GenderApplicability GetTargetGender(string targetGender)
        {
            if (!string.IsNullOrWhiteSpace(targetGender) &&
                Enum.TryParse<GenderApplicability>(targetGender.Trim(), ignoreCase: true, out var gender) &&
                Enum.IsDefined(typeof(GenderApplicability), gender))
            {
                return gender;
            }
            throw new BadRequestException($"Invalid target gender value '{targetGender}'. Allowed values: Male, Female, Unisex.");
        }

        public static string GetTargetGenderString(GenderApplicability? targetGender)
        {
            return targetGender?.ToString() ?? string.Empty;
        }

        public static UserGender GetUserGender(string userGender)
        {
            if (!string.IsNullOrWhiteSpace(userGender) &&
                Enum.TryParse<UserGender>(userGender.Trim(), ignoreCase: true, out var gender) &&
                Enum.IsDefined(typeof(UserGender), gender))
            {
                return gender;
            }
            throw new BadRequestException($"Invalid gender value '{userGender}'. Allowed values: Male, Female.");
        }

        public static string GetUserGenderString(UserGender? userGender)
        {
            return userGender?.ToString() ?? string.Empty;
        }
    }
}
