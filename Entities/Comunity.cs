using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Entities
{
    /// <summary>
    /// This is the representation of the Comunity table of the data layer
    /// </summary>
    public class Comunity
    {
        [Key]
        [Required]
        public Guid Id { get; set; }

        [Required]
        public Guid TeacherId { get; set; }

        [Required]
        [StringLength(120)]
        public string? Name { get; set; }

        [Required]
        [StringLength(254)]
        public string? Description { get; set; }

        [Required]
        public List<User> Users { get; set; } = new List<User>();

        [Required]
        public List<Post> PostsList { get; set; } = new List<Post>();

    }
}
