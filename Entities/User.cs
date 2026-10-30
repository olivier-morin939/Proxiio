using System;
using System.ComponentModel.DataAnnotations;
using Entities.Enums;


namespace Entities
{
    /// <summary>
    /// This is the representation of the User table of the data layer
    /// </summary>
    public class User
    {
        [Key]
        [Required]
        public Guid UserId { get; set; }

        [Required]
        [StringLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(254)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public Role Role { get; set; }

        [Required]
        public UserState UserState { get; set; }

        [Required]
        [StringLength(255)]
        public string Password { get; set; } = string.Empty;

        [Required]
        public DateTime DateOfBirth { get; set; }

        [Required]
        public bool ReceiveNewsLetter { get; set; }


        public override string ToString()
        {
            return $"{this.Email}";
        }


    }
}
