using System;
using System.Linq;
using System.Threading.Tasks;
using EventRegistrationSystem.Models;
using EventRegistrationSystem.Repositories;
using EventRegistrationSystem.Identity;
using Microsoft.AspNet.Identity;

namespace EventRegistrationSystem.Validation
{
    /// <summary>
    /// Business logic validation helper for event-related operations
    /// </summary>
    public class EventValidationService
    {
        private readonly IEventRepository _eventRepository;
        private readonly IRegistrationRepository _registrationRepository;
        private readonly IRoleRepository _roleRepository;

        public EventValidationService(IEventRepository eventRepository,
            IRegistrationRepository registrationRepository,
            IRoleRepository roleRepository)
        {
            _eventRepository = eventRepository;
            _registrationRepository = registrationRepository;
            _roleRepository = roleRepository;
        }

        /// <summary>
        /// Validates if a user can register for an event
        /// </summary>
        public ValidationResult ValidateEventRegistration(int eventId, string userId)
        {
            var eventEntity = _eventRepository.GetEventById(eventId);

            if (eventEntity == null)
            {
                return ValidationResult.Failure("Event not found.");
            }

            // Check if event date is in the past
            if (eventEntity.EventDate < DateTime.Now)
            {
                return ValidationResult.Failure("Cannot register for past events.");
            }

            // Check if already registered
            if (_registrationRepository.GetRegistration(eventId, userId) != null)
            {
                return ValidationResult.Failure("You are already registered for this event.");
            }

            // Check capacity (0 means unlimited)
            if (eventEntity.MaxAttendees > 0)
            {
                int registrationCount = _eventRepository.GetRegistrationCount(eventId);
                if (registrationCount >= eventEntity.MaxAttendees)
                {
                    return ValidationResult.Failure("This event is already at full capacity.");
                }
            }

            return ValidationResult.Success();
        }

        /// <summary>
        /// Validates if a user can cancel their registration
        /// </summary>
        public ValidationResult ValidateRegistrationCancellation(int eventId, string userId)
        {
            var registration = _registrationRepository.GetRegistration(eventId, userId);

            if (registration == null)
            {
                return ValidationResult.Failure("You are not registered for this event.");
            }

            var eventEntity = _eventRepository.GetEventById(eventId);
            if (eventEntity == null)
            {
                return ValidationResult.Failure("Event not found.");
            }

            // Optional: Add business rule for registration cancellation deadlines
            // For now, allow cancellation anytime before the event
            if (eventEntity.EventDate <= DateTime.Now)
            {
                return ValidationResult.Failure("Cannot cancel registration for events that have already started.");
            }

            return ValidationResult.Success();
        }

        /// <summary>
        /// Validates if a user can edit/delete an event
        /// </summary>
        public ValidationResult ValidateEventOwnership(int eventId, string userId, string[] userRoles)
        {
            var eventEntity = _eventRepository.GetEventById(eventId);

            if (eventEntity == null)
            {
                return ValidationResult.Failure("Event not found.");
            }

            // Admin can edit any event
            if (userRoles.Contains(Authorization.Roles.Admin))
            {
                return ValidationResult.Success();
            }

            // Event creator can edit their own event
            if (eventEntity.CreatedBy == userId)
            {
                return ValidationResult.Success();
            }

            return ValidationResult.Failure("You do not have permission to modify this event.");
        }

        /// <summary>
        /// Validates if an event date can be modified
        /// </summary>
        public ValidationResult ValidateEventDateChange(int eventId, DateTime newDate)
        {
            if (newDate <= DateTime.Now)
            {
                return ValidationResult.Failure("Event date must be in the future.");
            }

            // Check if there are existing registrations
            int registrationCount = _eventRepository.GetRegistrationCount(eventId);
            var eventEntity = _eventRepository.GetEventById(eventId);

            if (registrationCount > 0 && eventEntity != null)
            {
                // If moving date significantly (more than 24 hours), might need validation
                TimeSpan dateDifference = Math.Abs((newDate - eventEntity.EventDate).TotalHours) > 24
                    ? newDate - eventEntity.EventDate
                    : TimeSpan.Zero;

                if (Math.Abs(dateDifference.TotalHours) > 24)
                {
                    // This is a significant date change - could add warning or additional validation
                    // For now, allow it but could be extended to require notification to registered users
                }
            }

            return ValidationResult.Success();
        }
    }

    /// <summary>
    /// Business logic validation helper for user and role operations
    /// </summary>
    public class UserValidationService
    {
        private readonly IRoleRepository _roleRepository;

        public UserValidationService(IRoleRepository roleRepository)
        {
            _roleRepository = roleRepository;
        }

        /// <summary>
        /// Validates if an admin role can be removed from a user
        /// </summary>
        public ValidationResult ValidateAdminRoleRemoval(string userId)
        {
            // Check if this is the last administrator
            var adminUsers = _roleRepository.GetUsersInRole(Authorization.Roles.Admin);

            if (adminUsers.Count() <= 1 && adminUsers.Any(u => u.Id == userId))
            {
                return ValidationResult.Failure("Cannot remove the last administrator.");
            }

            return ValidationResult.Success();
        }

        /// <summary>
        /// Validates email uniqueness during registration or update
        /// </summary>
        public async Task<ValidationResult> ValidateEmailUniquenessAsync(string email, string currentUserId = null)
        {
            try
            {
                var userStore = new SqliteUserStore();
                var existingUser = await userStore.FindByEmailAsync(email);

                if (existingUser != null && existingUser.Id != currentUserId)
                {
                    return ValidationResult.Failure("An account with this email address already exists.");
                }

                return ValidationResult.Success();
            }
            catch (Exception ex)
            {
                // Log the exception in a real application
                return ValidationResult.Failure($"Unable to validate email uniqueness: {ex.Message}");
            }
        }

        /// <summary>
        /// Validates password complexity requirements
        /// </summary>
        public ValidationResult ValidatePasswordComplexity(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                return ValidationResult.Failure("Password is required.");
            }

            if (password.Length < 6)
            {
                return ValidationResult.Failure("Password must be at least 6 characters long.");
            }

            if (!password.Any(char.IsLetter))
            {
                return ValidationResult.Failure("Password must contain at least one letter.");
            }

            if (!password.Any(char.IsDigit))
            {
                return ValidationResult.Failure("Password must contain at least one number.");
            }

            return ValidationResult.Success();
        }
    }

    /// <summary>
    /// Represents the result of a validation operation
    /// </summary>
    public class ValidationResult
    {
        public bool IsValid { get; private set; }
        public string ErrorMessage { get; private set; }

        private ValidationResult(bool isValid, string errorMessage = null)
        {
            IsValid = isValid;
            ErrorMessage = errorMessage;
        }

        public static ValidationResult Success()
        {
            return new ValidationResult(true);
        }

        public static ValidationResult Failure(string errorMessage)
        {
            return new ValidationResult(false, errorMessage);
        }
    }
}