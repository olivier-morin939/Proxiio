using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Entities
{
    /// <summary>
    /// This is the representation of the Post table of the data layer
    /// </summary>
    public class Post
    {
        [Key]
        [Required]
        public Guid Id { get; set; }

        [Required]
        public Guid CommunityId { get; set; }

        [Required]
        public Guid UserId { get; set; }

        [Required]
        [StringLength(120)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(250)]
        public string Body { get; set; } = string.Empty;

        [Required]
        public List<string> ImagesPath { get; set; } = new List<string>();

        [Required]
        public List<string> AdditionalsPath { get; set; } = new List<string>();

        [Required]
        public DateTime CreatedAt { get; set; }

        [Required]
        public DateTime ModifiedAt { get; set; }
    }
}
