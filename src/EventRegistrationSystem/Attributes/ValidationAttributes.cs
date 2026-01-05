using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.RegularExpressions;
using EventRegistrationSystem.Identity;

namespace EventRegistrationSystem.Attributes
{
    /// <summary>
    /// Validates that the specified date is in the future
    /// </summary>
    public class FutureDateAttribute : ValidationAttribute
    {
        public FutureDateAttribute()
        {
            ErrorMessage = "The {0} must be a date in the future.";
        }

        public override bool IsValid(object value)
        {
            if (value == null)
                return true; // Let Required attribute handle null validation

            if (value is DateTime dateValue)
            {
                return dateValue > DateTime.Now;
            }

            return false;
        }
    }

    /// <summary>
    /// Validates email uniqueness during registration
    /// </summary>
    public class UniqueEmailAttribute : ValidationAttribute
    {
        public UniqueEmailAttribute()
        {
            ErrorMessage = "An account with this email address already exists.";
        }

        public override bool IsValid(object value)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
                return true; // Let Required attribute handle empty validation

            string email = value.ToString();

            try
            {
                // Use caching for better performance
                var validationTask = EventRegistrationSystem.Extensions.CachedValidationService.GetCachedEmailValidation(
                    email,
                    async (emailAddress) =>
                    {
                        var userStore = new SqliteUserStore();
                        var existingUser = await userStore.FindByEmailAsync(emailAddress);
                        return existingUser == null
                            ? EventRegistrationSystem.Validation.ValidationResult.Success()
                            : EventRegistrationSystem.Validation.ValidationResult.Failure("An account with this email address already exists.");
                    });

                var result = validationTask.Result;
                return result.IsValid;
            }
            catch
            {
                // If we can't validate uniqueness, allow validation to pass
                // Database constraints will catch duplicates at insertion
                return true;
            }
        }
    }

    /// <summary>
    /// Validates event capacity constraints
    /// </summary>
    public class CapacityValidationAttribute : ValidationAttribute
    {
        public CapacityValidationAttribute()
        {
            ErrorMessage = "Maximum attendees must be 0 (unlimited) or greater than 0.";
        }

        public override bool IsValid(object value)
        {
            if (value == null)
                return true;

            if (value is int intValue)
            {
                return intValue >= 0; // 0 means unlimited, positive values are valid capacity
            }

            return false;
        }
    }

    /// <summary>
    /// Validates password complexity requirements
    /// </summary>
    public class PasswordComplexityAttribute : ValidationAttribute
    {
        public PasswordComplexityAttribute()
        {
            ErrorMessage = "Password must be at least 6 characters long and contain a mix of letters and numbers.";
        }

        public override bool IsValid(object value)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
                return true; // Let Required and StringLength handle basic validation

            string password = value.ToString();

            // Must be at least 6 characters (but StringLength should handle this)
            if (password.Length < 6)
                return false;

            // Must contain at least one letter and one digit for complexity
            bool hasLetter = password.Any(char.IsLetter);
            bool hasDigit = password.Any(char.IsDigit);

            return hasLetter && hasDigit;
        }
    }

    /// <summary>
    /// Validates that a string has a maximum word count
    /// </summary>
    public class MaxWordsAttribute : ValidationAttribute
    {
        private readonly int _maxWords;

        public MaxWordsAttribute(int maxWords)
        {
            _maxWords = maxWords;
            ErrorMessage = $"The {{0}} cannot exceed {maxWords} words.";
        }

        public override bool IsValid(object value)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
                return true;

            string text = value.ToString();
            string[] words = text.Split(new char[] { ' ', '\t', '\n', '\r' },
                StringSplitOptions.RemoveEmptyEntries);

            return words.Length <= _maxWords;
        }
    }

    /// <summary>
    /// Validates that text doesn't contain prohibited characters or patterns
    /// </summary>
    public class SafeTextAttribute : ValidationAttribute
    {
        public SafeTextAttribute()
        {
            ErrorMessage = "The {0} contains invalid characters or patterns.";
        }

        public override bool IsValid(object value)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
                return true;

            string text = value.ToString();

            // Check for basic XSS patterns
            string[] dangerousPatterns = {
                "<script", "</script>", "javascript:", "vbscript:",
                "onload=", "onclick=", "onerror=", "onmouseover=",
                "eval(", "expression("
            };

            foreach (string pattern in dangerousPatterns)
            {
                if (text.IndexOf(pattern, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return false;
                }
            }

            return true;
        }
    }
}