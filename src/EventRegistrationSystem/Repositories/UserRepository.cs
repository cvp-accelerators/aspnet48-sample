using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using Dapper;
using EventRegistrationSystem.Data;
using EventRegistrationSystem.Models;
using EventRegistrationSystem.Authorization;

namespace EventRegistrationSystem.Repositories
{
    public class UserRepository : IUserRepository
    {
        public async Task<IEnumerable<AdminUserSummary>> GetAllUsersAsync()
        {
            using (var connection = DatabaseConfig.GetConnection())
            {
                connection.Open();

                // Get users with their roles
                var userRoleQuery = @"
                    SELECT u.Id, u.UserName, u.Email, u.EmailConfirmed, u.LockoutEnabled,
                           u.LockoutEndDateUtc, r.Name as RoleName
                    FROM AspNetUsers u
                    LEFT JOIN UserRoles ur ON u.Id = ur.UserId
                    LEFT JOIN Roles r ON ur.RoleId = r.RoleId
                    ORDER BY u.UserName";

                var userRoleResults = await connection.QueryAsync<dynamic>(userRoleQuery);

                // Group by user and build AdminUserSummary objects
                var userGroups = userRoleResults.GroupBy(x => x.Id);
                var users = new List<AdminUserSummary>();

                foreach (var userGroup in userGroups)
                {
                    var firstUser = userGroup.First();
                    users.Add(new AdminUserSummary
                    {
                        Id = firstUser.Id,
                        UserName = firstUser.UserName,
                        Email = firstUser.Email,
                        EmailConfirmed = firstUser.EmailConfirmed,
                        IsLocked = firstUser.LockoutEndDateUtc != null && firstUser.LockoutEndDateUtc > DateTime.UtcNow,
                        Roles = userGroup.Where(x => x.RoleName != null).Select(x => (string)x.RoleName).ToList(),
                        Statistics = await GetUserStatisticsAsync(firstUser.Id)
                    });
                }

                return users;
            }
        }

        public async Task<AdminUserSummary> GetUserByIdAsync(string userId)
        {
            using (var connection = DatabaseConfig.GetConnection())
            {
                connection.Open();

                var userQuery = @"
                    SELECT Id, UserName, Email, EmailConfirmed, LockoutEnabled, LockoutEndDateUtc
                    FROM AspNetUsers
                    WHERE Id = @UserId";

                var user = await connection.QueryFirstOrDefaultAsync<dynamic>(userQuery, new { UserId = userId });
                if (user == null) return null;

                var rolesQuery = @"
                    SELECT r.Name
                    FROM UserRoles ur
                    JOIN Roles r ON ur.RoleId = r.RoleId
                    WHERE ur.UserId = @UserId";

                var roles = await connection.QueryAsync<string>(rolesQuery, new { UserId = userId });

                return new AdminUserSummary
                {
                    Id = user.Id,
                    UserName = user.UserName,
                    Email = user.Email,
                    EmailConfirmed = user.EmailConfirmed,
                    IsLocked = user.LockoutEndDateUtc != null && user.LockoutEndDateUtc > DateTime.UtcNow,
                    Roles = roles,
                    Statistics = await GetUserStatisticsAsync(userId)
                };
            }
        }

        public async Task<IEnumerable<AdminUserSummary>> SearchUsersAsync(string searchTerm, string roleFilter = null)
        {
            using (var connection = DatabaseConfig.GetConnection())
            {
                connection.Open();

                var whereClause = "WHERE 1=1";
                var parameters = new DynamicParameters();

                if (!string.IsNullOrEmpty(searchTerm))
                {
                    whereClause += " AND (u.UserName LIKE @SearchTerm OR u.Email LIKE @SearchTerm)";
                    parameters.Add("SearchTerm", $"%{searchTerm}%");
                }

                if (!string.IsNullOrEmpty(roleFilter))
                {
                    whereClause += " AND EXISTS (SELECT 1 FROM UserRoles ur2 JOIN Roles r2 ON ur2.RoleId = r2.RoleId WHERE ur2.UserId = u.Id AND r2.Name = @RoleFilter)";
                    parameters.Add("RoleFilter", roleFilter);
                }

                var query = $@"
                    SELECT u.Id, u.UserName, u.Email, u.EmailConfirmed, u.LockoutEnabled,
                           u.LockoutEndDateUtc, r.Name as RoleName
                    FROM AspNetUsers u
                    LEFT JOIN UserRoles ur ON u.Id = ur.UserId
                    LEFT JOIN Roles r ON ur.RoleId = r.RoleId
                    {whereClause}
                    ORDER BY u.UserName";

                var results = await connection.QueryAsync<dynamic>(query, parameters);

                // Group by user and build AdminUserSummary objects
                var userGroups = results.GroupBy(x => x.Id);
                var users = new List<AdminUserSummary>();

                foreach (var userGroup in userGroups)
                {
                    var firstUser = userGroup.First();
                    users.Add(new AdminUserSummary
                    {
                        Id = firstUser.Id,
                        UserName = firstUser.UserName,
                        Email = firstUser.Email,
                        EmailConfirmed = firstUser.EmailConfirmed,
                        IsLocked = firstUser.LockoutEndDateUtc != null && firstUser.LockoutEndDateUtc > DateTime.UtcNow,
                        Roles = userGroup.Where(x => x.RoleName != null).Select(x => (string)x.RoleName).ToList(),
                        Statistics = await GetUserStatisticsAsync(firstUser.Id)
                    });
                }

                return users;
            }
        }

        public async Task<UserStatistics> GetUserStatisticsAsync(string userId)
        {
            using (var connection = DatabaseConfig.GetConnection())
            {
                connection.Open();

                // Get basic user stats
                var userStatsQuery = @"
                    SELECT
                        u.Id as UserId,
                        ISNULL(u.CreatedDate, GETDATE()) as RegistrationDate,
                        u.LastLoginDate,
                        ISNULL((SELECT COUNT(*) FROM Events WHERE CreatedBy = u.Id), 0) as EventsCreated,
                        ISNULL((SELECT COUNT(*) FROM Registrations WHERE UserId = u.Id), 0) as EventsRegistered,
                        ISNULL(u.LoginCount, 0) as TotalLogins
                    FROM AspNetUsers u
                    WHERE u.Id = @UserId";

                var stats = await connection.QueryFirstOrDefaultAsync<UserStatistics>(userStatsQuery, new { UserId = userId });

                return stats ?? new UserStatistics
                {
                    UserId = userId,
                    RegistrationDate = DateTime.UtcNow,
                    LastLoginDate = null,
                    EventsCreated = 0,
                    EventsRegistered = 0,
                    TotalLogins = 0
                };
            }
        }

        public async Task<bool> DeactivateUserAsync(string userId)
        {
            using (var connection = DatabaseConfig.GetConnection())
            {
                connection.Open();

                var query = @"
                    UPDATE AspNetUsers
                    SET LockoutEnabled = 1, LockoutEndDateUtc = @LockoutEnd
                    WHERE Id = @UserId";

                var rowsAffected = await connection.ExecuteAsync(query, new
                {
                    UserId = userId,
                    LockoutEnd = DateTime.UtcNow.AddYears(100) // Effectively permanent lockout
                });

                return rowsAffected > 0;
            }
        }

        public async Task<SystemStatistics> GetSystemStatisticsAsync()
        {
            using (var connection = DatabaseConfig.GetConnection())
            {
                connection.Open();

                var statsQuery = @"
                    SELECT
                        (SELECT COUNT(*) FROM AspNetUsers) as TotalUsers,
                        (SELECT COUNT(DISTINCT ur.UserId) FROM UserRoles ur JOIN Roles r ON ur.RoleId = r.RoleId WHERE r.Name = 'Admin') as TotalAdmins,
                        (SELECT COUNT(DISTINCT ur.UserId) FROM UserRoles ur JOIN Roles r ON ur.RoleId = r.RoleId WHERE r.Name = 'Organizer') as TotalOrganizers,
                        (SELECT COUNT(DISTINCT ur.UserId) FROM UserRoles ur JOIN Roles r ON ur.RoleId = r.RoleId WHERE r.Name = 'User') as TotalRegularUsers,
                        (SELECT COUNT(*) FROM Events) as TotalEvents,
                        (SELECT COUNT(*) FROM Registrations) as TotalRegistrations,
                        (SELECT COUNT(*) FROM AspNetUsers WHERE CAST(ISNULL(CreatedDate, GETDATE()) as DATE) = CAST(GETDATE() as DATE)) as NewUsersToday,
                        (SELECT COUNT(*) FROM AspNetUsers WHERE ISNULL(CreatedDate, GETDATE()) >= DATEADD(day, -7, GETDATE())) as NewUsersThisWeek,
                        (SELECT COUNT(*) FROM AspNetUsers WHERE CAST(ISNULL(LastLoginDate, GETDATE()) as DATE) = CAST(GETDATE() as DATE)) as ActiveUsersToday";

                return await connection.QueryFirstOrDefaultAsync<SystemStatistics>(statsQuery);
            }
        }

        public async Task<IEnumerable<ActivityLog>> GetRecentActivityAsync(int count = 50)
        {
            using (var connection = DatabaseConfig.GetConnection())
            {
                connection.Open();

                // Simple activity log - in a real system this would be more sophisticated
                var query = @"
                    SELECT TOP (@Count)
                        ROW_NUMBER() OVER (ORDER BY e.CreatedDate DESC) as Id,
                        e.CreatedDate as Timestamp,
                        e.CreatedBy as UserId,
                        u.UserName,
                        'Event Created' as Action,
                        'Event: ' + e.Title as Details,
                        '127.0.0.1' as IpAddress
                    FROM Events e
                    JOIN AspNetUsers u ON e.CreatedBy = u.Id

                    UNION ALL

                    SELECT TOP (@Count)
                        ROW_NUMBER() OVER (ORDER BY r.CreatedDate DESC) + 10000,
                        r.CreatedDate,
                        r.UserId,
                        u.UserName,
                        'Event Registration' as Action,
                        'Registered for: ' + e.Title as Details,
                        '127.0.0.1' as IpAddress
                    FROM Registrations r
                    JOIN AspNetUsers u ON r.UserId = u.Id
                    JOIN Events e ON r.EventId = e.EventId

                    ORDER BY Timestamp DESC";

                return await connection.QueryAsync<ActivityLog>(query, new { Count = count });
            }
        }

        public async Task<IEnumerable<ActivityLog>> GetUserActivityAsync(string userId, int count = 20)
        {
            using (var connection = DatabaseConfig.GetConnection())
            {
                connection.Open();

                var query = @"
                    SELECT TOP (@Count)
                        ROW_NUMBER() OVER (ORDER BY e.CreatedDate DESC) as Id,
                        e.CreatedDate as Timestamp,
                        e.CreatedBy as UserId,
                        u.UserName,
                        'Event Created' as Action,
                        'Event: ' + e.Title as Details,
                        '127.0.0.1' as IpAddress
                    FROM Events e
                    JOIN AspNetUsers u ON e.CreatedBy = u.Id
                    WHERE e.CreatedBy = @UserId

                    UNION ALL

                    SELECT TOP (@Count)
                        ROW_NUMBER() OVER (ORDER BY r.CreatedDate DESC) + 10000,
                        r.CreatedDate,
                        r.UserId,
                        u.UserName,
                        'Event Registration' as Action,
                        'Registered for: ' + e.Title as Details,
                        '127.0.0.1' as IpAddress
                    FROM Registrations r
                    JOIN AspNetUsers u ON r.UserId = u.Id
                    JOIN Events e ON r.EventId = e.EventId
                    WHERE r.UserId = @UserId

                    ORDER BY Timestamp DESC";

                return await connection.QueryAsync<ActivityLog>(query, new { UserId = userId, Count = count });
            }
        }

        public async Task<UserManagementViewModel> GetUsersPagedAsync(UserSearchRequest request)
        {
            using (var connection = DatabaseConfig.GetConnection())
            {
                connection.Open();

                var whereClause = "WHERE 1=1";
                var parameters = new DynamicParameters();

                if (!string.IsNullOrEmpty(request.SearchTerm))
                {
                    whereClause += " AND (u.UserName LIKE @SearchTerm OR u.Email LIKE @SearchTerm)";
                    parameters.Add("SearchTerm", $"%{request.SearchTerm}%");
                }

                if (!string.IsNullOrEmpty(request.RoleFilter))
                {
                    whereClause += " AND EXISTS (SELECT 1 FROM UserRoles ur2 JOIN Roles r2 ON ur2.RoleId = r2.RoleId WHERE ur2.UserId = u.Id AND r2.Name = @RoleFilter)";
                    parameters.Add("RoleFilter", request.RoleFilter);
                }

                // Get total count
                var countQuery = $@"
                    SELECT COUNT(DISTINCT u.Id)
                    FROM AspNetUsers u
                    LEFT JOIN UserRoles ur ON u.Id = ur.UserId
                    LEFT JOIN Roles r ON ur.RoleId = r.RoleId
                    {whereClause}";

                var totalCount = await connection.ExecuteScalarAsync<int>(countQuery, parameters);

                // Get paged results
                parameters.Add("Offset", (request.Page - 1) * request.PageSize);
                parameters.Add("PageSize", request.PageSize);

                var pagedQuery = $@"
                    SELECT u.Id, u.UserName, u.Email, u.EmailConfirmed, u.LockoutEnabled,
                           u.LockoutEndDateUtc, r.Name as RoleName
                    FROM AspNetUsers u
                    LEFT JOIN UserRoles ur ON u.Id = ur.UserId
                    LEFT JOIN Roles r ON ur.RoleId = r.RoleId
                    {whereClause}
                    ORDER BY u.UserName
                    OFFSET @Offset ROWS
                    FETCH NEXT @PageSize ROWS ONLY";

                var results = await connection.QueryAsync<dynamic>(pagedQuery, parameters);

                // Group by user and build AdminUserSummary objects
                var userGroups = results.GroupBy(x => x.Id);
                var users = new List<AdminUserSummary>();

                foreach (var userGroup in userGroups)
                {
                    var firstUser = userGroup.First();
                    users.Add(new AdminUserSummary
                    {
                        Id = firstUser.Id,
                        UserName = firstUser.UserName,
                        Email = firstUser.Email,
                        EmailConfirmed = firstUser.EmailConfirmed,
                        IsLocked = firstUser.LockoutEndDateUtc != null && firstUser.LockoutEndDateUtc > DateTime.UtcNow,
                        Roles = userGroup.Where(x => x.RoleName != null).Select(x => (string)x.RoleName).ToList(),
                        Statistics = await GetUserStatisticsAsync(firstUser.Id)
                    });
                }

                return new UserManagementViewModel
                {
                    Users = users,
                    SearchTerm = request.SearchTerm,
                    FilterRole = request.RoleFilter,
                    Pagination = new PaginationInfo
                    {
                        CurrentPage = request.Page,
                        PageSize = request.PageSize,
                        TotalItems = totalCount
                    }
                };
            }
        }
    }
}