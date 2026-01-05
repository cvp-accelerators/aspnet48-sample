using System.Collections.Generic;
using System.Threading.Tasks;
using EventRegistrationSystem.Authorization;
using EventRegistrationSystem.Models;
using Microsoft.AspNet.Identity.EntityFramework;

namespace EventRegistrationSystem.Repositories
{
    public interface IEventRepository
    {
        IEnumerable<Event> GetAllEvents();
        Event GetEventById(int eventId);
        IEnumerable<Event> GetEventsByCreator(string userId);
        int CreateEvent(Event eventEntity);
        bool UpdateEvent(Event eventEntity);
        bool DeleteEvent(int eventId);
        int GetRegistrationCount(int eventId);
    }

    public interface IRegistrationRepository
    {
        IEnumerable<Registration> GetRegistrationsByEventId(int eventId);
        IEnumerable<Registration> GetRegistrationsByUserId(string userId);
        Registration GetRegistration(int eventId, string userId);
        int CreateRegistration(Registration registration);
        bool CancelRegistration(int eventId, string userId);
    }

    public interface IRoleRepository
    {
        IEnumerable<UserRole> GetUserRoles(string userId);
        bool AddUserToRole(string userId, string roleName);
        bool RemoveUserFromRole(string userId, string roleName);
        bool UserIsInRole(string userId, string roleName);

        // Enhanced methods for admin interface
        Task<bool> CanRemoveRoleAsync(string userId, string roleName);
        Task<int> GetAdminCountAsync();
        Task<IEnumerable<string>> GetUserRolesAsync(string userId);
        Task<Dictionary<string, int>> GetUsersByRoleAsync();
    }

    public interface IUserRepository
    {
        Task<IEnumerable<AdminUserSummary>> GetAllUsersAsync();
        Task<AdminUserSummary> GetUserByIdAsync(string userId);
        Task<IEnumerable<AdminUserSummary>> SearchUsersAsync(string searchTerm, string roleFilter = null);
        Task<UserStatistics> GetUserStatisticsAsync(string userId);
        Task<bool> DeactivateUserAsync(string userId);
        Task<SystemStatistics> GetSystemStatisticsAsync();
        Task<IEnumerable<ActivityLog>> GetRecentActivityAsync(int count = 50);
        Task<IEnumerable<ActivityLog>> GetUserActivityAsync(string userId, int count = 20);
        Task<UserManagementViewModel> GetUsersPagedAsync(UserSearchRequest request);
    }
}