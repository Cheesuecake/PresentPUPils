
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace PresentPUPils.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required, StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [StringLength(100)]
        public string MiddleName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Program { get; set; }

        [StringLength(100)]
        public string? Faculty { get; set; }

        [StringLength(100)]
        public string? Course { get; set; }

        [StringLength(50)]
        public string? Section { get; set; }

        [Range(1, 4)]
        public int? YearLevel { get; set; }

        public bool IsAdmin { get; set; } = false;

        public bool IsDeleted { get; set; } = false;

        public string? ProfilePictureUrl { get; set; }

        public string FullName =>
            string.IsNullOrWhiteSpace(MiddleName)
                ? $"{FirstName} {LastName}".Trim()
                : $"{FirstName} {MiddleName} {LastName}".Trim();
    }
}
