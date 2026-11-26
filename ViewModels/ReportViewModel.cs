
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace CleanSpot.ViewModels
{
    public class ReportViewModel
    {
        [Required]
        public string Category { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(300)]
        public string Location { get; set; } = string.Empty;

        public IFormFile? Photo { get; set; }
    }
}
