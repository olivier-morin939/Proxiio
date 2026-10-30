using Entities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace ServiceContracts.DTO.PostLikes
{
    public class AddPostLikeRequest
    {

        [Required]
        public Guid PostId { get; set; }

        [Required]
        public Guid UserId { get; set; }

        public PostLike ToPostLike()
        {
            return new PostLike()
            {
                PostLikeId = Guid.NewGuid(),
                PostId = this.PostId,
                UserId = this.UserId
            };
        }
    }
}
