using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace EventHub.Models
{
    public class UserListItem
    {
        [ScaffoldColumn(false)]
        public string Id { get; set; }

        [Display(Name = "Full Name")]
        public string FullName { get; set; }

        [Display(Name = "Email")]
        public string Email { get; set; }

        [Display(Name = "Phone")]
        public string Phone { get; set; }

        [Display(Name = "Role")]
        public string Role { get; set; }

        [Display(Name = "Events")]
        public int EventCount { get; set; }

        [Display(Name = "Registrations")]
        public int RegistrationCount { get; set; }

        [ScaffoldColumn(false)]
        public bool IsCurrentUser { get; set; }

        [ScaffoldColumn(false)]
        public bool HasRecords
        {
            get { return EventCount > 0 || RegistrationCount > 0; }
        }

        [ScaffoldColumn(false)]
        public bool CanDelete { get; set; }

        [ScaffoldColumn(false)]
        public string DeleteBlockedReason { get; set; }
    }

    public class ManageUsersIndexViewModel
    {
        public string SearchString { get; set; }
        public string RoleFilter { get; set; }
        public IEnumerable<SelectListItem> RoleOptions { get; set; }
        public List<UserListItem> Users { get; set; }

        public int TotalUsers { get; set; }
        public int AdminCount { get; set; }
        public int AttendeeCount { get; set; }
    }

    public class UserCreateViewModel
    {
        [Required(ErrorMessage = "{0} is required")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} must be between {2} and {1} characters")]
        [RegularExpression(@"^[A-Z][a-z]+( [A-Z][a-z]+)*$",
            ErrorMessage = "Each word must start with a capital letter followed by small letters, e.g. John Doe")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "{0} is required")]
        [EmailAddress(ErrorMessage = "Enter a valid email")]
        [StringLength(100)]
        [Remote("IsEmailAvailable", "Account", ErrorMessage = "This email is already registered")]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required(ErrorMessage = "{0} is required")]
        [RegularExpression(@"^05\d{9}$", ErrorMessage = "Enter a mobile number like 05XXXXXXXXX")]
        [Display(Name = "Phone")]
        public string Phone { get; set; }

        [Required(ErrorMessage = "Please choose a role")]
        [Display(Name = "Role")]
        public string Role { get; set; }

        [Required(ErrorMessage = "{0} is required")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "{0} must be at least {2} characters")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; }

        [Required(ErrorMessage = "Please confirm the password")]
        [System.ComponentModel.DataAnnotations.Compare("Password", ErrorMessage = "Passwords do not match")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; }
    }

    public class UserEditViewModel
    {
        [HiddenInput(DisplayValue = false)]
        public string Id { get; set; }

        [Required(ErrorMessage = "{0} is required")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} must be between {2} and {1} characters")]
        [RegularExpression(@"^[A-Z][a-z]+( [A-Z][a-z]+)*$",
            ErrorMessage = "Each word must start with a capital letter followed by small letters, e.g. John Doe")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "{0} is required")]
        [EmailAddress(ErrorMessage = "Enter a valid email")]
        [StringLength(100)]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required(ErrorMessage = "{0} is required")]
        [RegularExpression(@"^05\d{9}$", ErrorMessage = "Enter a mobile number like 05XXXXXXXXX")]
        [Display(Name = "Phone")]
        public string Phone { get; set; }

        [Required(ErrorMessage = "Please choose a role")]
        [Display(Name = "Role")]
        public string Role { get; set; }

        [StringLength(100, MinimumLength = 6, ErrorMessage = "{0} must be at least {2} characters")]
        [DataType(DataType.Password)]
        [Display(Name = "New Password (optional)")]
        public string NewPassword { get; set; }

        [System.ComponentModel.DataAnnotations.Compare("NewPassword", ErrorMessage = "Passwords do not match")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm New Password")]
        public string ConfirmNewPassword { get; set; }

        [ScaffoldColumn(false)]
        public int EventCount { get; set; }

        [ScaffoldColumn(false)]
        public int RegistrationCount { get; set; }
    }
}