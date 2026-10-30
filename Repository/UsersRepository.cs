using Entities;
using Entities.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RepositoryContracts;
using System.Linq.Expressions;
using SerilogTimings;
namespace Repository
{
    /// <summary>
    /// The access to the data store of the User entity
    /// </summary>
    public class UsersRepository : IUsersRepository
    {
        private readonly ApplicationDbContext _db;
        private readonly ILogger<UsersRepository>? _logger;


        public UsersRepository(ApplicationDbContext db, ILogger<UsersRepository>? logger = null)
        {
            _db = db;
            _logger = logger;
        }

        private void LogOperation(string method, string operation, string arguments)
        {
            _logger?.LogInformation("[+][{Method}] {Operation} reached.", method, operation);
            _logger?.LogInformation("[+][{Method}] {Operation} received arguments: {Arguments}.", method, operation, arguments);
        }

        public async Task<User?> AddUser(User user)
        {
            LogOperation("POST", nameof(AddUser), $"UserId:{user.UserId}");
            using(Operation.Time("Time from AddUser to the database"))
            {
                await _db.AddAsync(user);
                int rowsAdded = await _db.SaveChangesAsync();

                if (rowsAdded <= 0)
                    return null;

                return user;
            }
        }

        public async Task<bool> DeleteUser(Guid userId)
        {
            LogOperation("POST", nameof(DeleteUser), $"UserId:{userId}");
            using (Operation.Time("Time from DeleteUser to the database"))
            {
                User? matchingUser = await _db.Users.FirstOrDefaultAsync(u => u.UserId == userId);

                if (matchingUser == null)
                    return false;

                _db.Users.Remove(matchingUser);
                int rowDeleted = await _db.SaveChangesAsync();

                return rowDeleted > 0;
            }
        }

        public async Task<List<User>> GetAllUsers()
        {
            LogOperation("GET", nameof(GetAllUsers), "(aucun)");
            using (Operation.Time("Time from GetAllUsers to the database"))
            {
                return await _db.Users.ToListAsync();
            }
        }

        public async Task<int> GetAllUsersCount()
        {
            LogOperation("GET", nameof(GetAllUsersCount), "(aucun)");
            using (Operation.Time("Time from GetAllUsersCount to the database"))
            {
                return await _db.Users.CountAsync();
            }
        }

        public async Task<List<User>> GetFilteredUsers(Expression<Func<User, bool>> predicate)
        {
            LogOperation("GET", nameof(GetFilteredUsers), "predicate: reçu");
            using (Operation.Time("Time from GetFilteredUsers to the database"))
            {
                return await _db.Users.Where(predicate).ToListAsync();
            }
        }

        public async Task<User?> GetUserById(Guid userId)
        {
            LogOperation("GET", nameof(GetUserById), $"UserId:{userId}");
            using (Operation.Time("Time from GetUserById to the database"))
            {
                return await _db.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            }
        }

        public async Task<User?> UpdateUser(User user)
        {
            LogOperation("POST", nameof(UpdateUser), $"UserId:{user.UserId}");
            using (Operation.Time("Time from UpdateUser to the database"))
            {
                User? matchingUser = await _db.Users.FirstOrDefaultAsync(u => u.UserId == user.UserId);

                if (matchingUser == null)
                    return null;

                matchingUser.Name = user.Name;
                matchingUser.Email = user.Email;
                matchingUser.Role = user.Role;
                matchingUser.UserState = user.UserState;
                matchingUser.DateOfBirth = user.DateOfBirth;
                matchingUser.ReceiveNewsLetter = user.ReceiveNewsLetter;
                int rowsUpdated = await _db.SaveChangesAsync();

                if (rowsUpdated <= 0)
                    return null;

                return matchingUser;
            }

        }
    }
}
