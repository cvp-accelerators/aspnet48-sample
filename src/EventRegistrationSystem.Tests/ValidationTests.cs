using System;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using EventRegistrationSystem.Attributes;
using EventRegistrationSystem.Models;
using EventRegistrationSystem.Validation;
using EventRegistrationSystem.Repositories;
using Moq;
using System.Linq;

namespace EventRegistrationSystem.Tests.Validation
{
    [TestClass]
    public class ValidationAttributeTests
    {
        [TestMethod]
        public void FutureDateAttribute_ValidFutureDate_ReturnsTrue()
        {
            // Arrange
            var attribute = new FutureDateAttribute();
            var futureDate = DateTime.Now.AddDays(1);

            // Act
            var result = attribute.IsValid(futureDate);

            // Assert
            Assert.IsTrue(result);
        }

        [TestMethod]
        public void FutureDateAttribute_PastDate_ReturnsFalse()
        {
            // Arrange
            var attribute = new FutureDateAttribute();
            var pastDate = DateTime.Now.AddDays(-1);

            // Act
            var result = attribute.IsValid(pastDate);

            // Assert
            Assert.IsFalse(result);
        }

        [TestMethod]
        public void FutureDateAttribute_NullValue_ReturnsTrue()
        {
            // Arrange
            var attribute = new FutureDateAttribute();

            // Act
            var result = attribute.IsValid(null);

            // Assert
            Assert.IsTrue(result, "Null values should be valid - let Required handle null validation");
        }

        [TestMethod]
        public void CapacityValidationAttribute_ValidCapacity_ReturnsTrue()
        {
            // Arrange
            var attribute = new CapacityValidationAttribute();

            // Act & Assert
            Assert.IsTrue(attribute.IsValid(0), "0 (unlimited) should be valid");
            Assert.IsTrue(attribute.IsValid(100), "Positive numbers should be valid");
            Assert.IsTrue(attribute.IsValid(10000), "Large numbers should be valid");
        }

        [TestMethod]
        public void CapacityValidationAttribute_InvalidCapacity_ReturnsFalse()
        {
            // Arrange
            var attribute = new CapacityValidationAttribute();

            // Act & Assert
            Assert.IsFalse(attribute.IsValid(-1), "Negative numbers should be invalid");
            Assert.IsFalse(attribute.IsValid(-100), "Negative numbers should be invalid");
        }

        [TestMethod]
        public void PasswordComplexityAttribute_ValidPassword_ReturnsTrue()
        {
            // Arrange
            var attribute = new PasswordComplexityAttribute();

            // Act & Assert
            Assert.IsTrue(attribute.IsValid("password123"), "Password with letters and numbers should be valid");
            Assert.IsTrue(attribute.IsValid("MyPassword1"), "Mixed case with numbers should be valid");
            Assert.IsTrue(attribute.IsValid("abcdef123456"), "Long password with requirements should be valid");
        }

        [TestMethod]
        public void PasswordComplexityAttribute_InvalidPassword_ReturnsFalse()
        {
            // Arrange
            var attribute = new PasswordComplexityAttribute();

            // Act & Assert
            Assert.IsFalse(attribute.IsValid("12345"), "Too short should be invalid");
            Assert.IsFalse(attribute.IsValid("password"), "No numbers should be invalid");
            Assert.IsFalse(attribute.IsValid("123456"), "No letters should be invalid");
            Assert.IsFalse(attribute.IsValid("abc"), "Too short should be invalid");
        }

        [TestMethod]
        public void SafeTextAttribute_SafeText_ReturnsTrue()
        {
            // Arrange
            var attribute = new SafeTextAttribute();

            // Act & Assert
            Assert.IsTrue(attribute.IsValid("Normal text content"));
            Assert.IsTrue(attribute.IsValid("Text with numbers 123"));
            Assert.IsTrue(attribute.IsValid("Text with symbols: -_+=[]"));
        }

        [TestMethod]
        public void SafeTextAttribute_DangerousText_ReturnsFalse()
        {
            // Arrange
            var attribute = new SafeTextAttribute();

            // Act & Assert
            Assert.IsFalse(attribute.IsValid("<script>alert('xss')</script>"));
            Assert.IsFalse(attribute.IsValid("javascript:alert('xss')"));
            Assert.IsFalse(attribute.IsValid("onclick=alert('xss')"));
            Assert.IsFalse(attribute.IsValid("eval(maliciousCode)"));
        }

        [TestMethod]
        public void MaxWordsAttribute_ValidWordCount_ReturnsTrue()
        {
            // Arrange
            var attribute = new MaxWordsAttribute(5);

            // Act & Assert
            Assert.IsTrue(attribute.IsValid("One two three"));
            Assert.IsTrue(attribute.IsValid("One two three four five"));
            Assert.IsTrue(attribute.IsValid("Single"));
        }

        [TestMethod]
        public void MaxWordsAttribute_ExcessiveWordCount_ReturnsFalse()
        {
            // Arrange
            var attribute = new MaxWordsAttribute(3);

            // Act
            var result = attribute.IsValid("One two three four five");

            // Assert
            Assert.IsFalse(result);
        }
    }

    [TestClass]
    public class EventValidationServiceTests
    {
        private Mock<IEventRepository> _mockEventRepo;
        private Mock<IRegistrationRepository> _mockRegistrationRepo;
        private Mock<IRoleRepository> _mockRoleRepo;
        private EventValidationService _service;

        [TestInitialize]
        public void Setup()
        {
            _mockEventRepo = new Mock<IEventRepository>();
            _mockRegistrationRepo = new Mock<IRegistrationRepository>();
            _mockRoleRepo = new Mock<IRoleRepository>();
            _service = new EventValidationService(_mockEventRepo.Object, _mockRegistrationRepo.Object, _mockRoleRepo.Object);
        }

        [TestMethod]
        public void ValidateEventRegistration_ValidRegistration_ReturnsSuccess()
        {
            // Arrange
            var eventEntity = new Event
            {
                EventId = 1,
                EventDate = DateTime.Now.AddDays(1),
                MaxAttendees = 100
            };

            _mockEventRepo.Setup(r => r.GetEventById(1)).Returns(eventEntity);
            _mockRegistrationRepo.Setup(r => r.GetRegistration(1, "user1")).Returns((Registration)null);
            _mockEventRepo.Setup(r => r.GetRegistrationCount(1)).Returns(50);

            // Act
            var result = _service.ValidateEventRegistration(1, "user1");

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [TestMethod]
        public void ValidateEventRegistration_EventNotFound_ReturnsFailure()
        {
            // Arrange
            _mockEventRepo.Setup(r => r.GetEventById(1)).Returns((Event)null);

            // Act
            var result = _service.ValidateEventRegistration(1, "user1");

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.AreEqual("Event not found.", result.ErrorMessage);
        }

        [TestMethod]
        public void ValidateEventRegistration_PastEvent_ReturnsFailure()
        {
            // Arrange
            var eventEntity = new Event
            {
                EventId = 1,
                EventDate = DateTime.Now.AddDays(-1),
                MaxAttendees = 100
            };

            _mockEventRepo.Setup(r => r.GetEventById(1)).Returns(eventEntity);

            // Act
            var result = _service.ValidateEventRegistration(1, "user1");

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.AreEqual("Cannot register for past events.", result.ErrorMessage);
        }

        [TestMethod]
        public void ValidateEventRegistration_AlreadyRegistered_ReturnsFailure()
        {
            // Arrange
            var eventEntity = new Event
            {
                EventId = 1,
                EventDate = DateTime.Now.AddDays(1),
                MaxAttendees = 100
            };

            var registration = new Registration { EventId = 1, UserId = "user1" };

            _mockEventRepo.Setup(r => r.GetEventById(1)).Returns(eventEntity);
            _mockRegistrationRepo.Setup(r => r.GetRegistration(1, "user1")).Returns(registration);

            // Act
            var result = _service.ValidateEventRegistration(1, "user1");

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.AreEqual("You are already registered for this event.", result.ErrorMessage);
        }

        [TestMethod]
        public void ValidateEventRegistration_EventFull_ReturnsFailure()
        {
            // Arrange
            var eventEntity = new Event
            {
                EventId = 1,
                EventDate = DateTime.Now.AddDays(1),
                MaxAttendees = 2
            };

            _mockEventRepo.Setup(r => r.GetEventById(1)).Returns(eventEntity);
            _mockRegistrationRepo.Setup(r => r.GetRegistration(1, "user1")).Returns((Registration)null);
            _mockEventRepo.Setup(r => r.GetRegistrationCount(1)).Returns(2);

            // Act
            var result = _service.ValidateEventRegistration(1, "user1");

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.AreEqual("This event is already at full capacity.", result.ErrorMessage);
        }

        [TestMethod]
        public void ValidateEventRegistration_UnlimitedCapacity_ReturnsSuccess()
        {
            // Arrange
            var eventEntity = new Event
            {
                EventId = 1,
                EventDate = DateTime.Now.AddDays(1),
                MaxAttendees = 0 // Unlimited
            };

            _mockEventRepo.Setup(r => r.GetEventById(1)).Returns(eventEntity);
            _mockRegistrationRepo.Setup(r => r.GetRegistration(1, "user1")).Returns((Registration)null);
            _mockEventRepo.Setup(r => r.GetRegistrationCount(1)).Returns(1000);

            // Act
            var result = _service.ValidateEventRegistration(1, "user1");

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [TestMethod]
        public void ValidateEventOwnership_AdminUser_ReturnsSuccess()
        {
            // Arrange
            var eventEntity = new Event
            {
                EventId = 1,
                CreatedBy = "other-user"
            };

            _mockEventRepo.Setup(r => r.GetEventById(1)).Returns(eventEntity);

            string[] adminRoles = { "Admin", "User" };

            // Act
            var result = _service.ValidateEventOwnership(1, "admin-user", adminRoles);

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [TestMethod]
        public void ValidateEventOwnership_EventCreator_ReturnsSuccess()
        {
            // Arrange
            var eventEntity = new Event
            {
                EventId = 1,
                CreatedBy = "event-creator"
            };

            _mockEventRepo.Setup(r => r.GetEventById(1)).Returns(eventEntity);

            string[] userRoles = { "Organizer", "User" };

            // Act
            var result = _service.ValidateEventOwnership(1, "event-creator", userRoles);

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [TestMethod]
        public void ValidateEventOwnership_UnauthorizedUser_ReturnsFailure()
        {
            // Arrange
            var eventEntity = new Event
            {
                EventId = 1,
                CreatedBy = "other-user"
            };

            _mockEventRepo.Setup(r => r.GetEventById(1)).Returns(eventEntity);

            string[] userRoles = { "User" };

            // Act
            var result = _service.ValidateEventOwnership(1, "unauthorized-user", userRoles);

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.AreEqual("You do not have permission to modify this event.", result.ErrorMessage);
        }

        [TestMethod]
        public void ValidateRegistrationCancellation_ValidCancellation_ReturnsSuccess()
        {
            // Arrange
            var eventEntity = new Event
            {
                EventId = 1,
                EventDate = DateTime.Now.AddDays(1)
            };

            var registration = new Registration { EventId = 1, UserId = "user1" };

            _mockRegistrationRepo.Setup(r => r.GetRegistration(1, "user1")).Returns(registration);
            _mockEventRepo.Setup(r => r.GetEventById(1)).Returns(eventEntity);

            // Act
            var result = _service.ValidateRegistrationCancellation(1, "user1");

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [TestMethod]
        public void ValidateRegistrationCancellation_NotRegistered_ReturnsFailure()
        {
            // Arrange
            _mockRegistrationRepo.Setup(r => r.GetRegistration(1, "user1")).Returns((Registration)null);

            // Act
            var result = _service.ValidateRegistrationCancellation(1, "user1");

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.AreEqual("You are not registered for this event.", result.ErrorMessage);
        }

        [TestMethod]
        public void ValidateEventDateChange_FutureDate_ReturnsSuccess()
        {
            // Arrange
            var futureDate = DateTime.Now.AddDays(7);

            // Act
            var result = _service.ValidateEventDateChange(1, futureDate);

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [TestMethod]
        public void ValidateEventDateChange_PastDate_ReturnsFailure()
        {
            // Arrange
            var pastDate = DateTime.Now.AddDays(-1);

            // Act
            var result = _service.ValidateEventDateChange(1, pastDate);

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.AreEqual("Event date must be in the future.", result.ErrorMessage);
        }
    }

    [TestClass]
    public class UserValidationServiceTests
    {
        private Mock<IRoleRepository> _mockRoleRepo;
        private UserValidationService _service;

        [TestInitialize]
        public void Setup()
        {
            _mockRoleRepo = new Mock<IRoleRepository>();
            _service = new UserValidationService(_mockRoleRepo.Object);
        }

        [TestMethod]
        public void ValidatePasswordComplexity_ValidPassword_ReturnsSuccess()
        {
            // Act
            var result = _service.ValidatePasswordComplexity("password123");

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [TestMethod]
        public void ValidatePasswordComplexity_TooShort_ReturnsFailure()
        {
            // Act
            var result = _service.ValidatePasswordComplexity("abc");

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(result.ErrorMessage.Contains("at least 6 characters"));
        }

        [TestMethod]
        public void ValidatePasswordComplexity_NoLetters_ReturnsFailure()
        {
            // Act
            var result = _service.ValidatePasswordComplexity("123456");

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(result.ErrorMessage.Contains("at least one letter"));
        }

        [TestMethod]
        public void ValidatePasswordComplexity_NoNumbers_ReturnsFailure()
        {
            // Act
            var result = _service.ValidatePasswordComplexity("password");

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(result.ErrorMessage.Contains("at least one number"));
        }

        [TestMethod]
        public void ValidateAdminRoleRemoval_MultipleAdmins_ReturnsSuccess()
        {
            // Arrange
            var adminUsers = new[]
            {
                new { Id = "admin1" },
                new { Id = "admin2" }
            };

            _mockRoleRepo.Setup(r => r.GetUsersInRole("Admin")).Returns(adminUsers);

            // Act
            var result = _service.ValidateAdminRoleRemoval("admin1");

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [TestMethod]
        public void ValidateAdminRoleRemoval_LastAdmin_ReturnsFailure()
        {
            // Arrange
            var adminUsers = new[]
            {
                new { Id = "admin1" }
            };

            _mockRoleRepo.Setup(r => r.GetUsersInRole("Admin")).Returns(adminUsers);

            // Act
            var result = _service.ValidateAdminRoleRemoval("admin1");

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.AreEqual("Cannot remove the last administrator.", result.ErrorMessage);
        }
    }

    [TestClass]
    public class ModelValidationTests
    {
        [TestMethod]
        public void Event_ValidModel_PassesValidation()
        {
            // Arrange
            var model = new Event
            {
                Name = "Test Event",
                Description = "A test event description",
                EventDate = DateTime.Now.AddDays(1),
                Location = "Test Location",
                MaxAttendees = 100
            };

            // Act
            var validationResults = TestHelper.ValidateModel(model);

            // Assert
            Assert.AreEqual(0, validationResults.Count, "Valid model should have no validation errors");
        }

        [TestMethod]
        public void Event_MissingRequiredFields_FailsValidation()
        {
            // Arrange
            var model = new Event
            {
                // Missing required fields
                EventDate = DateTime.Now.AddDays(1)
            };

            // Act
            var validationResults = TestHelper.ValidateModel(model);

            // Assert
            Assert.IsTrue(validationResults.Count > 0, "Model with missing required fields should have validation errors");
        }

        [TestMethod]
        public void RegisterViewModel_ValidModel_PassesValidation()
        {
            // Arrange
            var model = new RegisterViewModel
            {
                Email = "test@example.com",
                Password = "password123",
                ConfirmPassword = "password123"
            };

            // Act
            var validationResults = TestHelper.ValidateModel(model);

            // Assert
            Assert.AreEqual(0, validationResults.Count, "Valid model should have no validation errors");
        }

        [TestMethod]
        public void RegisterViewModel_InvalidEmail_FailsValidation()
        {
            // Arrange
            var model = new RegisterViewModel
            {
                Email = "invalid-email",
                Password = "password123",
                ConfirmPassword = "password123"
            };

            // Act
            var validationResults = TestHelper.ValidateModel(model);

            // Assert
            Assert.IsTrue(validationResults.Any(r => r.MemberNames.Contains("Email")),
                "Invalid email should cause validation error");
        }

        [TestMethod]
        public void RegisterViewModel_MismatchedPasswords_FailsValidation()
        {
            // Arrange
            var model = new RegisterViewModel
            {
                Email = "test@example.com",
                Password = "password123",
                ConfirmPassword = "different"
            };

            // Act
            var validationResults = TestHelper.ValidateModel(model);

            // Assert
            Assert.IsTrue(validationResults.Any(r => r.MemberNames.Contains("ConfirmPassword")),
                "Mismatched passwords should cause validation error");
        }
    }

    // Helper class for testing
    public static class TestHelper
    {
        public static System.Collections.Generic.List<System.ComponentModel.DataAnnotations.ValidationResult> ValidateModel(object model)
        {
            var validationResults = new System.Collections.Generic.List<System.ComponentModel.DataAnnotations.ValidationResult>();
            var validationContext = new System.ComponentModel.DataAnnotations.ValidationContext(model);
            System.ComponentModel.DataAnnotations.Validator.TryValidateObject(model, validationContext, validationResults, true);
            return validationResults;
        }
    }
}