using Entities;
using Entities.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.Logging;
using RepositoryContracts;
using SerilogTimings;
using System.Linq.Expressions;

namespace Repository
{

    public class PostsRepository : IPostsRepository
    {

        private const int DefaultFeedLimit = 30;
        private const int CommunityFeedLimit = 100;

        private readonly ApplicationDbContext _db;
        private readonly ILogger<PostsRepository>? _logger;

        public PostsRepository(ApplicationDbContext Db, ILogger<PostsRepository>? logger = null)
        {
            _db = Db;
            _logger = logger;
        }

        private void LogOperation(string method, string operation, string arguments)
        {
            _logger?.LogInformation("[+][{Method}] {Operation} reached.", method, operation);
            _logger?.LogInformation("[+][{Method}] {Operation} received arguments: {Arguments}.", method, operation, arguments);
        }

        public async Task<List<Post>> GetAllPosts()
        {
            LogOperation("GET", nameof(GetAllPosts), "(aucun)");
            using (Operation.Time("Time from GetAllPosts to the database"))
            {
                return await _db.Posts.AsNoTracking().OrderByDescending(p => p.CreatedAt).ToListAsync();
            }
        }

        public async Task<int> GetPostCount()
        {
            LogOperation("GET", nameof(GetPostCount), "(aucun)");
            using (Operation.Time("Time from GetPostCount to the database"))
            {
                return await _db.Posts.CountAsync();
            }
        }

        public async Task<Post?> GetPostByPostId(Guid PostId)
        {
            LogOperation("GET", nameof(GetPostByPostId), $"PostId:{PostId}");
            using (Operation.Time("Time from GetPostByPostId to the database"))
            {
                return await _db.Posts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == PostId);
            }
        }

        public async Task<Post?> AddPost(Post NewPost)
        {
            LogOperation("POST", nameof(AddPost), $"PostId:{NewPost.Id}");
            using (Operation.Time("Time from AddPost to the database"))
            {
                _db.Posts.Add(NewPost);
                int RowsAffected = await _db.SaveChangesAsync();

                if (RowsAffected <= 0)
                    return null;

                return NewPost;
            }
        }

        // ExecuteDeleteAsync (EF Core 7+) deletes directly in SQL without loading the entity.
        public async Task<int> DeletePostByPostId(Guid PostId)
        {
            LogOperation("POST", nameof(DeletePostByPostId), $"PostId:{PostId}");
            using (Operation.Time("Time from DeletePostByPostId to the database"))
            {
                return await _db.Posts.Where(p => p.Id == PostId).ExecuteDeleteAsync();
            }
        }

        public async Task<Post?> UpdatePost(Post PostToUpdate)
        {
            LogOperation("POST", nameof(UpdatePost), $"PostId:{PostToUpdate.Id}");
            using (Operation.Time("Time from UpdatePost to the database"))
            {
                // Attach then flag only the editable fields: no SELECT and the UPDATE only touches these columns.
                EntityEntry<Post> Entry = _db.Posts.Attach(PostToUpdate);
                Entry.Property(p => p.Title).IsModified = true;
                Entry.Property(p => p.Body).IsModified = true;
                Entry.Property(p => p.ImagesPath).IsModified = true;
                Entry.Property(p => p.AdditionalsPath).IsModified = true;
                Entry.Property(p => p.ModifiedAt).IsModified = true;

                int RowsAffected = await _db.SaveChangesAsync();

                if (RowsAffected <= 0)
                    return null;

                return PostToUpdate;
            }
        }

        public async Task<List<PostFeedItem>> GetCommunityFeed(Guid? CommunityId = null)
        {
            LogOperation("GET", nameof(GetCommunityFeed), $"CommunityId:{CommunityId}");
            using (Operation.Time("Time from GetCommunityFeed to the database"))
            {
                // Filtering on the posts before the joins reduces the rows to join
                IQueryable<Post> PostsQuery = _db.Posts.AsNoTracking();

                if (CommunityId.HasValue)
                    PostsQuery = PostsQuery.Where(p => p.CommunityId == CommunityId.Value);

                IQueryable<PostFeedItem> FeedQuery =
                    from p in PostsQuery
                    join u in _db.Users.AsNoTracking() on p.UserId equals u.UserId
                    join c in _db.Comunities.AsNoTracking() on p.CommunityId equals c.Id
                    orderby p.CreatedAt descending
                    select new PostFeedItem
                    {
                        Post = p,
                        AuthorName = u.Name,
                        CommunityId = c.Id,
                        CommunityName = c.Name,
                        CommunityDescription = c.Description
                    };

                int Limit = CommunityId.HasValue ? CommunityFeedLimit : DefaultFeedLimit;

                return await FeedQuery.Take(Limit).ToListAsync();
            }
        }

        public async Task<List<Post>> GetAllPostsByComunity(Guid ComId)
        {
            LogOperation("GET", nameof(GetAllPostsByComunity), $"CommunityId:{ComId}");
            using (Operation.Time("Time from GetAllPostsByComunity to the database"))
            {
                return await _db.Posts.AsNoTracking().Where(p => p.CommunityId == ComId).OrderByDescending(p => p.CreatedAt).ToListAsync();
            }
        }

        public async Task<List<Post>> GetAllFilteredPostsByComunitiy(Expression<Func<Post, bool>> Predicate)
        {
            LogOperation("GET", nameof(GetAllFilteredPostsByComunitiy), "predicate: reçu");
            using (Operation.Time("Time from GetAllFilteredPostsByComunitiy to the database"))
            {
                return await _db.Posts.AsNoTracking().Where(Predicate).OrderByDescending(p => p.CreatedAt).ToListAsync();
            }
        }

        public async Task<Dictionary<Guid, int>> GetReportCountsByPostIds(List<Guid> PostIds)
        {
            LogOperation("GET", nameof(GetReportCountsByPostIds), $"PostIdsCount:{PostIds.Count}");
            using (Operation.Time("Time from GetReportCountsByPostIds to the database"))
            {
                if (PostIds.Count == 0)
                    return new Dictionary<Guid, int>();

                // The grouping is done in SQL: only (PostId, Count) pairs come back instead of every report.
                return await _db.Reports.AsNoTracking()
                    .Where(r => PostIds.Contains(r.PostId))
                    .GroupBy(r => r.PostId)
                    .Select(group => new { PostId = group.Key, Count = group.Count() })
                    .ToDictionaryAsync(item => item.PostId, item => item.Count);
            }
        }

        public async Task<bool> CommunityExists(Guid ComId)
        {
            LogOperation("GET", nameof(CommunityExists), $"CommunityId:{ComId}");
            using (Operation.Time("Time from CommunityExists to the database"))
            {
                return await _db.Comunities.AnyAsync(c => c.Id == ComId);
            }
        }

        public async Task<bool> UserExists(Guid UserId)
        {
            LogOperation("GET", nameof(UserExists), $"UserId:{UserId}");
            using (Operation.Time("Time from UserExists to the database"))
            {
                return await _db.Users.AnyAsync(u => u.UserId == UserId);
            }
        }
    }
}
