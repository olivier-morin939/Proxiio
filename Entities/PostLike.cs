using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Entities
{
    /// <summary>
    /// This is the representation of the PostLike table of the data layer
    /// </summary>
    public class PostLike
    {
        [Key]
        [Required]
        public Guid PostLikeId { get; set; }

        [Required]
        public Guid PostId { get; set; }

        [Required]
        public Guid UserId { get; set; }
    }
}
