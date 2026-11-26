
using System.ComponentModel.DataAnnotations;

namespace CleanSpot.ViewModels
{
    public class LoginViewModel
    {
        [Required]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select Citizen or Admin.")]
        [RegularExpression("^(Citizen|Admin)$",
            ErrorMessage = "Please select a valid account type.")]
        public string Role { get; set; } = "Citizen";

        public bool RememberMe { get; set; }
    }
}
