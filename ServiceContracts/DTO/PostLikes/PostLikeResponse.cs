using Entities;
using System.ComponentModel.DataAnnotations;


namespace ServiceContracts.DTO.PostLikes
{
    public class PostLikeResponse
    {
        [Required]
        public Guid PostLikeId { get; set; }

        [Required]
        public Guid PostId { get; set; }

        [Required]
        public Guid UserId { get; set; }
    }



    public static class PostLikeResponseExtension
    {
        public static PostLikeResponse ToPostLikeResponse(this PostLike postLike)
        {
            return new PostLikeResponse()
            {
                PostLikeId = postLike.PostLikeId,
                PostId = postLike.PostId,
                UserId = postLike.UserId
            };
        }
    }


}
