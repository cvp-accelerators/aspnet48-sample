﻿using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using Dapper;
using EventRegistrationSystem.Attributes;
using EventRegistrationSystem.Authorization;
using EventRegistrationSystem.Data;
using EventRegistrationSystem.Identity;
using EventRegistrationSystem.Models;
using EventRegistrationSystem.Repositories;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;
using Microsoft.AspNet.Identity.Owin;

namespace EventRegistrationSystem.Controllers
{
    [Authorize]
    [AuthorizeRoles(Roles.Admin)]
    public class AdminController : Controller
    {
        private readonly IRoleRepository _roleRepository;
        private readonly IUserRepository _userRepository;
        private ApplicationUserManager _userManager;

        public AdminController(IRoleRepository roleRepository, IUserRepository userRepository, ApplicationUserManager userManager = null)
        {
            _roleRepository = roleRepository;
            _userRepository = userRepository;
            _userManager = userManager;
        }

        protected ApplicationUserManager UserManager => _userManager ?? HttpContext.GetOwinContext().GetUserManager<ApplicationUserManager>();

        // GET: Admin
        public async Task<ActionResult> Index()
        {
            var systemStats = await _userRepository.GetSystemStatisticsAsync();
            var recentActivity = await _userRepository.GetRecentActivityAsync(20);
            var usersByRole = await _roleRepository.GetUsersByRoleAsync();

            var viewModel = new AdminDashboardViewModel
            {
                SystemStats = systemStats,
                RecentActivities = recentActivity,
                UsersByRole = usersByRole
            };

            return View(viewModel);
        }

        // GET: Admin/Dashboard
        public async Task<ActionResult> Dashboard()
        {
            return await Index();
        }

        // GET: Admin/Users
        public async Task<ActionResult> Users(string searchTerm = null, string roleFilter = null, int page = 1, int pageSize = 20)
        {
            var request = new UserSearchRequest
            {
                SearchTerm = searchTerm,
                RoleFilter = roleFilter,
                Page = page,
                PageSize = pageSize
            };

            var viewModel = await _userRepository.GetUsersPagedAsync(request);
            return View(viewModel);
        }

        // GET: Admin/UserDetails/userId
        public async Task<ActionResult> UserDetails(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return HttpNotFound();
            }

            var user = UserManager.FindById(id);
            if (user == null)
            {
                return HttpNotFound();
            }

            var userStats = await _userRepository.GetUserStatisticsAsync(id);
            var userRoles = await _roleRepository.GetUserRolesAsync(id);
            var userActivity = await _userRepository.GetUserActivityAsync(id, 10);

            var viewModel = new AdminUserDetailViewModel
            {
                Id = user.Id,
                UserName = user.UserName,
                Email = user.Email,
                EmailConfirmed = user.EmailConfirmed,
                PhoneNumber = user.PhoneNumber,
                PhoneNumberConfirmed = user.PhoneNumberConfirmed,
                TwoFactorEnabled = user.TwoFactorEnabled,
                LockoutEndDateUtc = user.LockoutEndDateUtc,
                LockoutEnabled = user.LockoutEnabled,
                AccessFailedCount = user.AccessFailedCount,
                Statistics = userStats,
                Roles = userRoles,
                RecentActivity = userActivity
            };

            return View(viewModel);
        }

        // GET: Admin/UserRoles/userId
        public async Task<ActionResult> UserRoles(string id)
        {
            var user = UserManager.FindById(id);
            if (user == null)
            {
                return HttpNotFound();
            }

            var currentRoles = await _roleRepository.GetUserRolesAsync(id);
            var availableRoles = new[] { Roles.Admin, Roles.Organizer, Roles.User };
            var canRemoveAdmin = await _roleRepository.CanRemoveRoleAsync(id, Roles.Admin);

            var viewModel = new UserRoleViewModel
            {
                UserId = id,
                UserName = user.UserName,
                Email = user.Email,
                CurrentRoles = currentRoles,
                AvailableRoles = availableRoles,
                CanRemoveAdmin = canRemoveAdmin
            };

            return View(viewModel);
        }

        // POST: Admin/AddRole
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AddRole(RoleManagementRequest request)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Invalid request data.";
                return RedirectToAction("UserRoles", new { id = request.UserId });
            }

            var user = UserManager.FindById(request.UserId);
            if (user == null)
            {
                return HttpNotFound();
            }

            var success = _roleRepository.AddUserToRole(request.UserId, request.RoleName);
            if (success)
            {
                // Log the activity
                await LogAdminAction($"Added role '{request.RoleName}' to user '{user.UserName}'");
                TempData["SuccessMessage"] = $"Added {user.UserName} to the {request.RoleName} role.";
            }
            else
            {
                TempData["ErrorMessage"] = $"Failed to add {user.UserName} to the {request.RoleName} role.";
            }

            return RedirectToAction("UserRoles", new { id = request.UserId });
        }

        // POST: Admin/RemoveRole
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RemoveRole(RoleManagementRequest request)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Invalid request data.";
                return RedirectToAction("UserRoles", new { id = request.UserId });
            }

            var user = UserManager.FindById(request.UserId);
            if (user == null)
            {
                return HttpNotFound();
            }

            // Check if we can remove this role
            var canRemove = await _roleRepository.CanRemoveRoleAsync(request.UserId, request.RoleName);
            if (!canRemove)
            {
                TempData["ErrorMessage"] = "Cannot remove the last administrator.";
                return RedirectToAction("UserRoles", new { id = request.UserId });
            }

            var success = _roleRepository.RemoveUserFromRole(request.UserId, request.RoleName);
            if (success)
            {
                // Log the activity
                await LogAdminAction($"Removed role '{request.RoleName}' from user '{user.UserName}'");
                TempData["SuccessMessage"] = $"Removed {user.UserName} from the {request.RoleName} role.";
            }
            else
            {
                TempData["ErrorMessage"] = $"Failed to remove {user.UserName} from the {request.RoleName} role.";
            }

            return RedirectToAction("UserRoles", new { id = request.UserId });
        }

        // POST: Admin/DeactivateUser/userId
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeactivateUser(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return HttpNotFound();
            }

            var user = UserManager.FindById(id);
            if (user == null)
            {
                return HttpNotFound();
            }

            // Don't allow deactivating the last admin
            var isAdmin = _roleRepository.UserIsInRole(id, Roles.Admin);
            if (isAdmin)
            {
                var adminCount = await _roleRepository.GetAdminCountAsync();
                if (adminCount <= 1)
                {
                    TempData["ErrorMessage"] = "Cannot deactivate the last administrator.";
                    return RedirectToAction("UserDetails", new { id });
                }
            }

            var success = await _userRepository.DeactivateUserAsync(id);
            if (success)
            {
                // Log the activity
                await LogAdminAction($"Deactivated user '{user.UserName}'");
                TempData["SuccessMessage"] = $"User {user.UserName} has been deactivated.";
            }
            else
            {
                TempData["ErrorMessage"] = $"Failed to deactivate user {user.UserName}.";
            }

            return RedirectToAction("Users");
        }

        // AJAX endpoint for user search
        [HttpPost]
        public async Task<JsonResult> SearchUsers(UserSearchRequest request)
        {
            try
            {
                var result = await _userRepository.GetUsersPagedAsync(request);
                return Json(new { success = true, data = result });
            }
            catch (System.Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // Legacy methods for backward compatibility
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddToRole(string userId, string roleName)
        {
            return AddRole(new RoleManagementRequest { UserId = userId, RoleName = roleName }).Result;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RemoveFromRole(string userId, string roleName)
        {
            return RemoveRole(new RoleManagementRequest { UserId = userId, RoleName = roleName }).Result;
        }

        private async Task LogAdminAction(string action)
        {
            // Simple logging - in a real system, you'd want more sophisticated logging
            // For now, we'll just store it as a simple record
            // This could be enhanced to use a proper logging framework
            System.Diagnostics.Debug.WriteLine($"[ADMIN ACTION] {User.Identity.GetUserName()}: {action} at {System.DateTime.UtcNow}");
        }
    }
}
