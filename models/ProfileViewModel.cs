using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace EventHub.Models
{
    public class ProfileViewModel
    {
        [Required(ErrorMessage = "{0} is required")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} must be between {2} and {1} characters")]
        [RegularExpression(@"^[A-Z][a-z]+( [A-Z][a-z]+)*$",
            ErrorMessage = "Each word must start with a capital letter followed by small letters, e.g. John Doe")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "{0} is required")]
        [EmailAddress(ErrorMessage = "Enter a valid email address")]
        [StringLength(100)]
        [Remote("IsEmailAvailable", "Profile", ErrorMessage = "This email is already used by another account")]
        [Display(Name = "Email Address")]
        public string Email { get; set; }

        [RegularExpression(@"^05\d{9}$", ErrorMessage = "Enter a mobile number like 05XXXXXXXXX")]
        [Display(Name = "Phone Number")]
        public string Phone { get; set; }
    }

    public class ProfilePasswordViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "{0} is required")]
        [DataType(DataType.Password)]
        [Display(Name = "Current Password")]
        public string CurrentPassword { get; set; }

        [Required(ErrorMessage = "{0} is required")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "{0} must be at least {2} characters")]
        [DataType(DataType.Password)]
        [Display(Name = "New Password")]
        public string NewPassword { get; set; }

        [Required(ErrorMessage = "Please confirm the new password")]
        [System.ComponentModel.DataAnnotations.Compare("NewPassword", ErrorMessage = "Passwords do not match")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm New Password")]
        public string ConfirmPassword { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!string.IsNullOrEmpty(NewPassword) && NewPassword == CurrentPassword)
                yield return new ValidationResult("New password must be different from the current one",
                                                  new[] { "NewPassword" });
        }
    }

    public class ProfilePageViewModel
    {
        public ProfileViewModel Info { get; set; }
        public ProfilePasswordViewModel Password { get; set; }

        public string DisplayName { get; set; }
        public string RoleName { get; set; }
        public int TotalRegistrations { get; set; }
        public int UpcomingRegistrations { get; set; }

        public string Initials
        {
            get
            {
                var parts = (DisplayName ?? "").Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) return "?";
                if (parts.Length == 1) return parts[0].Substring(0, 1).ToUpper();
                return (parts[0].Substring(0, 1) + parts[parts.Length - 1].Substring(0, 1)).ToUpper();
            }
        }
    }
}