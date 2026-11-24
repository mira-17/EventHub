using System.ComponentModel.DataAnnotations;

namespace EventHub.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Enter a valid email")]
        [Display(Name = "Email *")]
        public string email { get; set; }

        [Required(ErrorMessage = "Password is required")]
        [DataType(DataType.Password)]
        [Display(Name = "Password *")]
        public string password { get; set; }

        [Display(Name = "Remember me")]
        public bool RememberMe { get; set; }
    }
}