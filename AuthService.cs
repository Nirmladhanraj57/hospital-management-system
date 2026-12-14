using System;
using System.Collections.Generic;
using System.Linq;

namespace HospitalManagementSystem
{
    /// <summary>
    /// Generic in-memory user store for staff login.
    /// Add entries to the list below to create more accounts.
    /// </summary>
    public class AppUser
    {
        public string Username { get; }
        public string Password { get; }
        public string DisplayName { get; }
        public string Role { get; }

        public AppUser(string username, string password, string displayName, string role)
        {
            Username = username;
            Password = password;
            DisplayName = displayName;
            Role = role;
        }
    }

    public class AuthService
    {
        private readonly List<AppUser> _users;

        public AuthService()
        {
            _users = new List<AppUser>
            {
                new AppUser("admin", "admin123", "System Administrator", "Administrator"),
                new AppUser("staff", "staff123", "Hospital Staff", "Staff")
            };
        }

        public (bool Success, string Message, AppUser? User) Authenticate(string? username, string? password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                return (false, "Username and password are required.", null);
            }

            var user = _users.FirstOrDefault(u =>
                string.Equals(u.Username, username.Trim(), StringComparison.OrdinalIgnoreCase));

            if (user == null || user.Password != password)
            {
                return (false, "Invalid username or password.", null);
            }

            return (true, "Login successful.", user);
        }
    }
}
