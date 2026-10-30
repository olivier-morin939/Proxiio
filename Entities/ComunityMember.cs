using Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations;


namespace Entities
{
    /// <summary>
    /// This is the representation of the ComunityMember table of the data layer
    /// </summary>
    public class ComunityMember
    {
        [Required]
        public Guid ComunityId { get; set; }

        [Required]
        public Guid UserId { get; set; }

        [Required]
        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

        [Required]
        public ComunityRole Role { get; set; } = ComunityRole.Member;
    }
}
