using System;
using System.ComponentModel.DataAnnotations;
using Entities.Enums;

namespace Entities
{
    /// <summary>
    /// This is the representation of the Signal table of the data layer
    /// </summary>
    public class Signal
    {
        [Key]
        [Required]
        public Guid Id { get; set; }

        [Required]
        [StringLength(120)]
        public string? ProblemName { get;  set;  }

        [Required]
        [StringLength(254)]
        public string? ProblemDescription { get; set; }

        [Required]
        public BugSignalLevel Level { get; set; }

        [Required]
        public BugSignalStatus Status { get; set; }

        [Required]
        public bool IsConfirmed { get; set; }




    }
}
