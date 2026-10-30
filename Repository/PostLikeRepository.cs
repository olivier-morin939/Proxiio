using Entities;
using Entities.Contexts;
using Microsoft.Extensions.Logging;
using RepositoryContracts;
using SerilogTimings;

namespace Repository
{
    public class PostLikeRepository : IPostLikesRepository
    {
        private readonly ApplicationDbContext _db;

        private readonly ILogger<PostLikeRepository>? _logger;

        public PostLikeRepository(ApplicationDbContext db, ILogger<PostLikeRepository>? logger = null)
        {
            _db = db;
            _logger = logger;
        }


        private void LogOperation(string method, string operation, string arguments)
        {
            _logger?.LogInformation("[+][{Method}] {Operation} reached.", method, operation);
            _logger?.LogInformation("[+][{Method}] {Operation} received arguments: {Arguments}.", method, operation, arguments);
        }

        public async Task<PostLike> AddLikeToEntity(PostLike newPostLike)
        {
            LogOperation("POSTLIKE", nameof(newPostLike), $"PostLikeId:{newPostLike.PostLikeId}");
            using (Operation.Time("Time from AddLikeToEntity to the database"))
            {
                await _db.PostLikes.AddAsync(newPostLike);
                int rowsAdded = await _db.SaveChangesAsync();
                if(rowsAdded <= 0)
                {
                    throw new InvalidOperationException("An problem occured while adding the like to the post.");
                }

                return newPostLike;
            }
        }

        public async Task<bool> RemoveLikeToEntity(PostLike postLikeToDelete)
        {
            LogOperation("POSTLIKE", nameof(postLikeToDelete), $"PostLikeId:{postLikeToDelete.PostLikeId}");
            using (Operation.Time("Time from RemoveLikeToEntity to the database"))
            {
                _db.PostLikes.Remove(postLikeToDelete);
                int rowsDeleted = await _db.SaveChangesAsync();
                return rowsDeleted > 0;
            }
        }
    }
}
