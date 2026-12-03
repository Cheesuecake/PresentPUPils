using System.ComponentModel.DataAnnotations;

namespace PresentPUPils.Models
{
    public class RegisterViewModel
    {
        [Required, Display(Name = "Last Name")]
        public string LastName {  get; set; } = string.Empty;

        [Required, Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Required, Display(Name = "Middle Name (optional")]
        public string MiddleName { get; set; }

        [Required, EmailAddress, Display(Name = "PUP Webmail")]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        [Compare(nameof(ConfirmPassword), ErrorMessage = "Passwords do not match.")]
        public string Password { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set;} = string.Empty;

        [Required]
        public string Role {  get; set; } = "Student";

        public string? Faculty { get; set; }
        public string? Course { get; set; }
        public string? Section { get; set; }
        public int? YearLevel { get; set; }
    }
}
