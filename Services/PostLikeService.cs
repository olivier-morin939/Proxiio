using ServiceContracts;
using RepositoryContracts;
using ServiceContracts.DTO.PostLikes;
using Entities;

namespace Services
{
    public class PostLikeService : IPostLikesService
    {
        private readonly IPostLikesRepository _repository;
        private readonly IPostsRepository _postsRepository;
        private readonly IUsersRepository _usersRepository;

        public PostLikeService(IPostLikesRepository repository, IPostsRepository postsRepository, IUsersRepository usersRepository)
        {
            _repository = repository;
            _postsRepository = postsRepository;
            _usersRepository = usersRepository;
        }

        public async Task<PostLikeResponse> AddLikeToEntity(AddPostLikeRequest postLikeRequest)
        {
            User? foundUser = await _usersRepository.GetUserById(postLikeRequest.UserId);
            if (foundUser == null)
                throw new KeyNotFoundException("This user has not been found in the system.");

            Post? foundPost = await _postsRepository.GetPostByPostId(postLikeRequest.PostId);
            if (foundPost == null)
                throw new KeyNotFoundException("This post has not been found in the system.");

            PostLike newPostLike = await _repository.AddLikeToEntity(postLikeRequest.ToPostLike());
            return newPostLike.ToPostLikeResponse();
        }

        public async Task<bool> DeleteLikeToEntity(DeletePostLikeRequest deletePostLikeRequest)
        {
            User? foundUser = await _usersRepository.GetUserById(deletePostLikeRequest.UserId);
            if (foundUser == null)
                throw new KeyNotFoundException("This user has not been found in the system.");

            Post? foundPost = await _postsRepository.GetPostByPostId(deletePostLikeRequest.PostId);
            if (foundPost == null)
                throw new KeyNotFoundException("This post has not been found in the system.");

            bool isDeleted = await _repository.RemoveLikeToEntity(deletePostLikeRequest.ToPostLike());

            if (!isDeleted)
                throw new InvalidOperationException("An problem occured while deleting the like in the system");

            return isDeleted;
        }
    }
}
