using System.ComponentModel.DataAnnotations;

namespace PresentPUPils.Models
{
    public class Student
    {
        public int Id { get; set; }

        [Required, StringLength(20)]
        public string StudentNumber { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Course { get; set; }

        [StringLength(50)]
        public string? Section { get; set; }

        public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
    }
}