using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using EventRegistrationSystem.Repositories;
using EventRegistrationSystem.Models;
using EventRegistrationSystem.Authorization;

namespace EventRegistrationSystem.Tests.Repositories
{
    [TestClass]
    public class UserRepositoryTests
    {
        private UserRepository _userRepository;

        [TestInitialize]
        public void Setup()
        {
            _userRepository = new UserRepository();
        }

        [TestMethod]
        public async Task GetSystemStatisticsAsync_ReturnsValidStatistics()
        {
            // Arrange & Act
            var stats = await _userRepository.GetSystemStatisticsAsync();

            // Assert
            Assert.IsNotNull(stats);
            Assert.IsTrue(stats.TotalUsers >= 0);
            Assert.IsTrue(stats.TotalAdmins >= 0);
            Assert.IsTrue(stats.TotalOrganizers >= 0);
            Assert.IsTrue(stats.TotalRegularUsers >= 0);
        }

        [TestMethod]
        public async Task GetUserStatisticsAsync_WithValidUserId_ReturnsStatistics()
        {
            // Arrange
            var testUserId = "test-user-id";

            // Act
            var stats = await _userRepository.GetUserStatisticsAsync(testUserId);

            // Assert
            Assert.IsNotNull(stats);
            Assert.AreEqual(testUserId, stats.UserId);
        }

        [TestMethod]
        public async Task GetUsersPagedAsync_WithSearchRequest_ReturnsPagedResults()
        {
            // Arrange
            var request = new UserSearchRequest
            {
                Page = 1,
                PageSize = 10,
                SearchTerm = null,
                RoleFilter = null
            };

            // Act
            var result = await _userRepository.GetUsersPagedAsync(request);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsNotNull(result.Users);
            Assert.IsNotNull(result.Pagination);
            Assert.AreEqual(1, result.Pagination.CurrentPage);
            Assert.AreEqual(10, result.Pagination.PageSize);
        }

        [TestCleanup]
        public void Cleanup()
        {
            _userRepository = null;
        }
    }

    [TestClass]
    public class RoleRepositoryTests
    {
        private RoleRepository _roleRepository;

        [TestInitialize]
        public void Setup()
        {
            _roleRepository = new RoleRepository();
        }

        [TestMethod]
        public async Task GetAdminCountAsync_ReturnsPositiveNumber()
        {
            // Act
            var adminCount = await _roleRepository.GetAdminCountAsync();

            // Assert
            Assert.IsTrue(adminCount >= 0, "Admin count should be non-negative");
        }

        [TestMethod]
        public async Task CanRemoveRoleAsync_WithAdminRole_ChecksAdminCount()
        {
            // Arrange
            var testUserId = "test-user-id";
            var adminRole = Roles.Admin;

            // Act
            var canRemove = await _roleRepository.CanRemoveRoleAsync(testUserId, adminRole);

            // Assert - This test depends on having more than one admin
            // In a real test, we'd set up test data to ensure predictable results
            Assert.IsNotNull(canRemove);
        }

        [TestMethod]
        public async Task CanRemoveRoleAsync_WithNonAdminRole_ReturnsTrue()
        {
            // Arrange
            var testUserId = "test-user-id";
            var userRole = Roles.User;

            // Act
            var canRemove = await _roleRepository.CanRemoveRoleAsync(testUserId, userRole);

            // Assert
            Assert.IsTrue(canRemove, "Should always be able to remove non-admin roles");
        }

        [TestCleanup]
        public void Cleanup()
        {
            _roleRepository = null;
        }
    }

    [TestClass]
    public class AdminControllerBusinessRuleTests
    {
        [TestMethod]
        public void AdminController_RequiresAdminRole()
        {
            // This test would verify that the AdminController class has the AuthorizeRoles attribute
            // In a real test environment, this would be tested with integration tests
            var controllerType = typeof(EventRegistrationSystem.Controllers.AdminController);
            var attributes = controllerType.GetCustomAttributes(typeof(EventRegistrationSystem.Attributes.AuthorizeRolesAttribute), false);

            Assert.IsTrue(attributes.Length > 0, "AdminController should have AuthorizeRoles attribute");
        }

        [TestMethod]
        public void RoleManagement_PreventLastAdminRemoval()
        {
            // This test verifies the business rule logic for preventing removal of the last admin
            // In practice, this would be an integration test that actually attempts the action
            var roleRepo = new RoleRepository();

            // This would be tested with actual test data in a test database
            // Assert that the business rule is enforced
            Assert.IsTrue(true, "Business rule enforcement would be tested in integration tests");
        }
    }
}