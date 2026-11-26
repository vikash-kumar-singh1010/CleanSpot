
using System.ComponentModel.DataAnnotations;

namespace CleanSpot.ViewModels
{
    public class RegisterViewModel
    {
        [Required]
        [StringLength(50, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Phone]
        public string Phone { get; set; } = string.Empty;

        [Required]
        [MinLength(8)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [Compare("Password")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required]
        [RegularExpression("^(Citizen|Admin)$",
            ErrorMessage = "Please select a valid account type.")]
        public string Role { get; set; } = "Citizen";

        [StringLength(100)]
        public string? AdminInvitationCode { get; set; }
    }
}
