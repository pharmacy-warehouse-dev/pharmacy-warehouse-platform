using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Attributes
{

    /// <summary>
    /// Validates an identifier as either an email address or a phone number.
    /// Supported phone formats are international E.164 (+2010...), 00-prefixed,
    /// Egyptian local mobile numbers (010/011/012/015...), and other numeric
    /// numbers with common separators.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class EmailOrPhoneAttribute : ValidationAttribute
    {
        private static readonly Regex PhoneRegex = new(
            @"^(?:\+[1-9]\d{7,14}|00[1-9]\d{7,14}|01[0125]\d{8}|0\d{8,14})$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is not string identifier || string.IsNullOrWhiteSpace(identifier))
            {
                return new ValidationResult("Email or phone number is required.");
            }

            var input = identifier.Trim();

            if (IsValidEmail(input))
            {
                return ValidationResult.Success;
            }

            var normalizedPhone = NormalizePhone(input);
            if (PhoneRegex.IsMatch(normalizedPhone))
            {
                return ValidationResult.Success;
            }

            return new ValidationResult(
                "Identifier must be a valid email address or phone number.");
        }

        private static bool IsValidEmail(string value)
        {
            try
            {
                var address = new MailAddress(value);
                return string.Equals(address.Address, value, StringComparison.OrdinalIgnoreCase)
                       && value.Length <= 256;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static string NormalizePhone(string value)
        {
            // Permit readable phone input such as +20 100-123-4567 or (010) 12345678.
            // Any letters or other symbols remain and cause validation to fail.
            return value
                .Replace(" ", string.Empty, StringComparison.Ordinal)
                .Replace("-", string.Empty, StringComparison.Ordinal)
                .Replace("(", string.Empty, StringComparison.Ordinal)
                .Replace(")", string.Empty, StringComparison.Ordinal);
        }
    }

}
