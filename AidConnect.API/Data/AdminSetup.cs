
using AidConnect.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AidConnect.API.Data
{
    public static class AdminSetup
    {
        public static async Task CreateAdminAsync(
            ApplicationDbContext context)
        {
            await CreateUserIfNotExists(
                context,
                "admin@aidconnect.com",
                "AidConnect Admin",
                "Admin",
                "Admin@Connect2026!",
                "0700000000"
            );

            await CreateUserIfNotExists(
                context,
                "systemadmin@aidconnect.com",
                "AidConnect System Administrator",
                "System Administrator",
                "SystemAdmin@Connect2026!",
                "0720000000"
            );

            await CreateUserIfNotExists(
                context,
                "coordinator@aidconnect.com",
                "Emergency Coordinator",
                "Emergency Coordinator",
                "Coordinator@Connect2026!",
                "0710000000"
            );
        }

        private static async Task CreateUserIfNotExists(
            ApplicationDbContext context,
            string email,
            string fullName,
            string role,
            string password,
            string phoneNumber)
        {
            bool userExists = await context.Users
                .AnyAsync(u => u.Email == email);

            if (userExists)
            {
                return;
            }

            var user = new User
            {
                FullName = fullName,
                Email = email,
                PhoneNumber = phoneNumber,
                Role = role,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var passwordHasher = new PasswordHasher<User>();

            user.PasswordHash = passwordHasher.HashPassword(
                user,
                password
            );

            context.Users.Add(user);
            await context.SaveChangesAsync();
        }
    }
}

