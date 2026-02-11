// UserService.cs
using Dapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Oralink.Models;
using System.Threading.Tasks;

namespace Oralink.Services
{
    public class UserService : IUserService
    {
        private readonly string _connectionString;
        private readonly PasswordHasher<User> _passwordHasher;

        public UserService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _passwordHasher = new PasswordHasher<User>();
        }

        public async Task<User> GetUserByEmail(string email)
        {
            using var connection = new SqlConnection(_connectionString);
            var sql = @"
                SELECT Id, Name, Role, Email, HashPassword, CreatedAt
                FROM Users
                WHERE Email = @Email";

            return await connection.QueryFirstOrDefaultAsync<User>(sql, new { Email = email });
        }

        public async Task<User> AuthenticateUser(string email, string password)
        {
            var user = await GetUserByEmail(email);
            if (user == null) return null;

            var result = _passwordHasher.VerifyHashedPassword(user, user.HashPassword, password);

            // include SuccessRehashNeeded
            return result == PasswordVerificationResult.Success ||
                   result == PasswordVerificationResult.SuccessRehashNeeded
                   ? user
                   : null;
        }
    }
}
