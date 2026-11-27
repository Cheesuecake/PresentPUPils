using System.ComponentModel.DataAnnotations;

namespace PresentPUPils.Models
{
    public class Student
    {
        public int Id { get; set; }

        [Required]
        public string StudentNumber { get; set; } = string.Empty;

        [Required]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        public string LastName { get; set; } = string.Empty;

        public string? Course { get; set; }
        public string? Section { get; set; }
    }
}