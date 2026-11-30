using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace EventHub.Models
{
    // Manage Users (page 16): view, add, edit and delete user records.
    // Week 8 "View Models": users come from ASP.NET Identity (AspNetUsers), while their
    // events and registrations are in EventHubDB. These classes put both together for the views.

    // ---------- one row of the Manage Users list, also used by the Delete page ----------
    public class UserListItem
    {
        public string Id { get; set; }

        [Display(Name = "Full Name")]
        public string FullName { get; set; }

        [Display(Name = "Email")]
        public string Email { get; set; }

        [Display(Name = "Phone")]
        public string Phone { get; set; }

        [Display(Name = "Role")]
        public string Role { get; set; }

        // Events this user created (only admins create events)
        [Display(Name = "Events")]
        public int EventCount { get; set; }

        // All registrations of this user, cancelled ones included
        [Display(Name = "Registrations")]
        public int RegistrationCount { get; set; }

        // True for the admin who is logged in now
        public bool IsCurrentUser { get; set; }

        // Rule: a user who has events or registrations can't be deleted
        public bool HasRecords
        {
            get { return EventCount > 0 || RegistrationCount > 0; }
        }

        // Set by the controller: false when deleting is not allowed, with the reason
        public bool CanDelete { get; set; }
        public string DeleteBlockedReason { get; set; }
    }

    // ---------- the Manage Users page: search box, role filter and the list ----------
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

    // ---------- Add User form ----------
    // Same rules as the Sign Up form (RegisterViewModel), plus the role the admin chooses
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

    // ---------- Edit User form ----------
    // No [Remote] on Email: the user's own email would show as "already registered".
    // The controller checks that the email is not used by a different user.
    // Password is optional: leave it empty to keep the current password.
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

        // Shown on the form, not posted back
        public int EventCount { get; set; }
        public int RegistrationCount { get; set; }
    }
}
