using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using System.Runtime.Caching;
using EventRegistrationSystem.Validation;

namespace EventRegistrationSystem.Extensions
{
    /// <summary>
    /// Cached validation service to improve performance of frequently accessed validation operations
    /// </summary>
    public class CachedValidationService
    {
        private static readonly MemoryCache _cache = MemoryCache.Default;
        private static readonly ConcurrentDictionary<string, object> _lockObjects = new ConcurrentDictionary<string, object>();
        private const int DefaultCacheExpirationMinutes = 5;

        /// <summary>
        /// Cache validation results for email uniqueness to reduce database hits
        /// </summary>
        public static async Task<ValidationResult> GetCachedEmailValidation(string email, Func<string, Task<ValidationResult>> validationFunc)
        {
            if (string.IsNullOrWhiteSpace(email))
                return ValidationResult.Failure("Email is required.");

            string cacheKey = $"email_validation_{email.ToLowerInvariant()}";

            // Check cache first
            var cachedResult = _cache.Get(cacheKey) as ValidationResult;
            if (cachedResult != null)
            {
                return cachedResult;
            }

            // Use a lock object per email to prevent concurrent validation of the same email
            var lockObject = _lockObjects.GetOrAdd(cacheKey, _ => new object());

            ValidationResult result;
            lock (lockObject)
            {
                // Double-check cache after acquiring lock
                cachedResult = _cache.Get(cacheKey) as ValidationResult;
                if (cachedResult != null)
                {
                    return cachedResult;
                }

                // Perform validation
                result = validationFunc(email).Result;

                // Cache successful validations for a shorter time, failures for longer
                // This helps with performance but doesn't cache false positives for too long
                TimeSpan expiration = result.IsValid
                    ? TimeSpan.FromMinutes(2)  // Shorter cache for valid emails (they might be registered soon)
                    : TimeSpan.FromMinutes(DefaultCacheExpirationMinutes); // Longer cache for invalid emails

                _cache.Set(cacheKey, result, DateTimeOffset.UtcNow.Add(expiration));
            }

            // Clean up lock object after use to prevent memory leaks
            _lockObjects.TryRemove(cacheKey, out _);

            return result;
        }

        /// <summary>
        /// Cache event registration counts to reduce database queries
        /// </summary>
        public static int GetCachedRegistrationCount(int eventId, Func<int, int> getCountFunc)
        {
            string cacheKey = $"event_registration_count_{eventId}";

            var cachedCount = _cache.Get(cacheKey);
            if (cachedCount != null)
            {
                return (int)cachedCount;
            }

            var count = getCountFunc(eventId);

            // Cache registration count for 1 minute - it changes frequently during registration periods
            _cache.Set(cacheKey, count, DateTimeOffset.UtcNow.AddMinutes(1));

            return count;
        }

        /// <summary>
        /// Invalidate caches related to an event when registrations change
        /// </summary>
        public static void InvalidateEventCache(int eventId)
        {
            string countCacheKey = $"event_registration_count_{eventId}";
            _cache.Remove(countCacheKey);
        }

        /// <summary>
        /// Invalidate email validation cache when a user registers
        /// </summary>
        public static void InvalidateEmailCache(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return;

            string cacheKey = $"email_validation_{email.ToLowerInvariant()}";
            _cache.Remove(cacheKey);
        }

        /// <summary>
        /// Cache user roles to reduce database queries for permission checks
        /// </summary>
        public static string[] GetCachedUserRoles(string userId, Func<string, string[]> getRolesFunc)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return new string[0];

            string cacheKey = $"user_roles_{userId}";

            var cachedRoles = _cache.Get(cacheKey) as string[];
            if (cachedRoles != null)
            {
                return cachedRoles;
            }

            var roles = getRolesFunc(userId);

            // Cache user roles for 10 minutes - they don't change frequently
            _cache.Set(cacheKey, roles, DateTimeOffset.UtcNow.AddMinutes(10));

            return roles;
        }

        /// <summary>
        /// Invalidate user role cache when roles are modified
        /// </summary>
        public static void InvalidateUserRoleCache(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return;

            string cacheKey = $"user_roles_{userId}";
            _cache.Remove(cacheKey);
        }

        /// <summary>
        /// Clear all validation caches (useful for testing or administrative operations)
        /// </summary>
        public static void ClearAllCaches()
        {
            var field = typeof(MemoryCache).GetField("_coherentState", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var coherentState = field.GetValue(_cache);
            var entriesCollection = coherentState.GetType().GetProperty("EntriesCollection", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var entries = (System.Collections.IDictionary)entriesCollection.GetValue(coherentState);

            var keysToRemove = new string[entries.Count];
            var i = 0;
            foreach (System.Collections.DictionaryEntry entry in entries)
            {
                keysToRemove[i++] = entry.Key.ToString();
            }

            foreach (var key in keysToRemove)
            {
                if (key.StartsWith("email_validation_") ||
                    key.StartsWith("event_registration_count_") ||
                    key.StartsWith("user_roles_"))
                {
                    _cache.Remove(key);
                }
            }

            _lockObjects.Clear();
        }
    }

    /// <summary>
    /// Async validation helpers for better performance
    /// </summary>
    public static class AsyncValidationHelpers
    {
        /// <summary>
        /// Batch validate multiple items asynchronously
        /// </summary>
        public static async Task<ValidationResult[]> ValidateBatchAsync<T>(T[] items, Func<T, Task<ValidationResult>> validator)
        {
            var tasks = new Task<ValidationResult>[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                tasks[i] = validator(items[i]);
            }

            return await Task.WhenAll(tasks);
        }

        /// <summary>
        /// Validate with timeout to prevent hanging operations
        /// </summary>
        public static async Task<ValidationResult> ValidateWithTimeoutAsync<T>(T item, Func<T, Task<ValidationResult>> validator, int timeoutMs = 5000)
        {
            try
            {
                var validationTask = validator(item);
                var timeoutTask = Task.Delay(timeoutMs);

                var completedTask = await Task.WhenAny(validationTask, timeoutTask);

                if (completedTask == timeoutTask)
                {
                    return ValidationResult.Failure("Validation timeout - please try again.");
                }

                return await validationTask;
            }
            catch (Exception ex)
            {
                return ValidationResult.Failure($"Validation error: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Optimized validation patterns for common scenarios
    /// </summary>
    public static class ValidationOptimizations
    {
        /// <summary>
        /// Fast fail validation - stops on first failure
        /// </summary>
        public static ValidationResult ValidateSequential(params Func<ValidationResult>[] validators)
        {
            foreach (var validator in validators)
            {
                var result = validator();
                if (!result.IsValid)
                {
                    return result; // Fast fail - return first error
                }
            }

            return ValidationResult.Success();
        }

        /// <summary>
        /// Collect all validation errors (slower but more comprehensive for forms)
        /// </summary>
        public static ValidationResult ValidateAll(params Func<ValidationResult>[] validators)
        {
            var errors = new System.Collections.Generic.List<string>();

            foreach (var validator in validators)
            {
                var result = validator();
                if (!result.IsValid)
                {
                    errors.Add(result.ErrorMessage);
                }
            }

            if (errors.Count == 0)
            {
                return ValidationResult.Success();
            }

            return ValidationResult.Failure(string.Join(" ", errors));
        }

        /// <summary>
        /// Conditional validation - only validate if condition is met
        /// </summary>
        public static ValidationResult ValidateIf(bool condition, Func<ValidationResult> validator)
        {
            if (!condition)
            {
                return ValidationResult.Success();
            }

            return validator();
        }

        /// <summary>
        /// Cached property validation to avoid repeated expensive operations
        /// </summary>
        public static ValidationResult ValidateWithCache<T>(T item, Func<T, ValidationResult> validator, string cacheKey = null, int cacheMinutes = 5)
        {
            if (cacheKey == null)
            {
                cacheKey = $"validation_{item.GetHashCode()}";
            }

            var cached = MemoryCache.Default.Get(cacheKey) as ValidationResult;
            if (cached != null)
            {
                return cached;
            }

            var result = validator(item);
            MemoryCache.Default.Set(cacheKey, result, DateTimeOffset.UtcNow.AddMinutes(cacheMinutes));

            return result;
        }
    }
}