using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EventRegistrationSystem.Models
{
    public class AdminDashboardViewModel
    {
        public SystemStatistics SystemStats { get; set; }
        public IEnumerable<ActivityLog> RecentActivities { get; set; }
        public Dictionary<string, int> UsersByRole { get; set; }
    }

    public class UserManagementViewModel
    {
        public IEnumerable<AdminUserSummary> Users { get; set; }
        public PaginationInfo Pagination { get; set; }
        public string SearchTerm { get; set; }
        public string FilterRole { get; set; }
    }

    public class AdminUserSummary
    {
        public string Id { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
        public bool EmailConfirmed { get; set; }
        public DateTime? LastLogin { get; set; }
        public bool IsLocked { get; set; }
        public IEnumerable<string> Roles { get; set; }
        public UserStatistics Statistics { get; set; }
    }

    public class UserRoleViewModel
    {
        public string UserId { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
        public IEnumerable<string> CurrentRoles { get; set; }
        public IEnumerable<string> AvailableRoles { get; set; }
        public bool CanRemoveAdmin { get; set; }
    }

    public class AdminUserDetailViewModel
    {
        public string Id { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
        public bool EmailConfirmed { get; set; }
        public string PhoneNumber { get; set; }
        public bool PhoneNumberConfirmed { get; set; }
        public bool TwoFactorEnabled { get; set; }
        public DateTime? LockoutEndDateUtc { get; set; }
        public bool LockoutEnabled { get; set; }
        public int AccessFailedCount { get; set; }
        public UserStatistics Statistics { get; set; }
        public IEnumerable<string> Roles { get; set; }
        public IEnumerable<ActivityLog> RecentActivity { get; set; }
    }

    public class SystemStatistics
    {
        public int TotalUsers { get; set; }
        public int TotalAdmins { get; set; }
        public int TotalOrganizers { get; set; }
        public int TotalRegularUsers { get; set; }
        public int TotalEvents { get; set; }
        public int TotalRegistrations { get; set; }
        public int NewUsersToday { get; set; }
        public int NewUsersThisWeek { get; set; }
        public int ActiveUsersToday { get; set; }
    }

    public class UserStatistics
    {
        public string UserId { get; set; }
        public DateTime RegistrationDate { get; set; }
        public DateTime? LastLoginDate { get; set; }
        public int EventsCreated { get; set; }
        public int EventsRegistered { get; set; }
        public int TotalLogins { get; set; }
    }

    public class ActivityLog
    {
        public int Id { get; set; }
        public DateTime Timestamp { get; set; }
        public string UserId { get; set; }
        public string UserName { get; set; }
        public string Action { get; set; }
        public string Details { get; set; }
        public string IpAddress { get; set; }
    }

    public class PaginationInfo
    {
        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
        public int TotalItems { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalItems / PageSize);
        public bool HasPreviousPage => CurrentPage > 1;
        public bool HasNextPage => CurrentPage < TotalPages;
    }

    public class RoleManagementRequest
    {
        [Required]
        public string UserId { get; set; }

        [Required]
        public string RoleName { get; set; }
    }

    public class UserSearchRequest
    {
        public string SearchTerm { get; set; }
        public string RoleFilter { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}