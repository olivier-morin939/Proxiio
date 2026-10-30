using System;
using System.ComponentModel.DataAnnotations;
using Entities.Enums;


namespace Entities
{
    /// <summary>
    /// This is the representation of the Report table of the data layer
    /// </summary>
    public class Report
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid PostId { get; set; }
        [Required]
        public ReportType TypeOfReport { get; set; }

        [Required]
        [StringLength(254)]
        public string? MessageOfReport { get; set; }

        [Required]
        public ReportStatus StatusOfReport { get; set;}

    }
}
