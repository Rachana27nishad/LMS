
using System.ComponentModel.DataAnnotations;

namespace LMS.ViewModels
{
    public class EditTeacherViewModel
    {
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "Teacher name is required.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Enter a valid phone number.")]
        [Display(Name = "Phone Number")]
        public string? PhoneNumber { get; set; }
    }
}
