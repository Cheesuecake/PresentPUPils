using System.ComponentModel.DataAnnotations;

namespace PresentPUPils.Models
{
    public class EditAccountInformationViewModel
    {
        [Required, StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? MiddleName { get; set; }

        [Required, EmailAddress, StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Program { get; set; }

        [Range(1, 4)]
        public int? YearLevel { get; set; }

        [StringLength(50)]
        public string? Section { get; set; }

        public string? CurrentPassword { get; set; }
        public string? NewPassword { get; set; }
        public string? ConfirmPassword { get; set; }
    }
}
