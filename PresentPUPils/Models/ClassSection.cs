using System.ComponentModel.DataAnnotations;

namespace PresentPUPils.Models
{
    public class ClassSection
    {
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string SubjectName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Faculty { get; set; }

        [StringLength(100)]
        public string? Course { get; set; }

        [StringLength(50)]
        public string? YearLevel { get; set; }

        [Required, StringLength(50)]
        public string Section { get; set; } = string.Empty;

        [StringLength(150)]
        public string? Schedule { get; set; }

        public bool IsArchived { get; set; } = false;

        public string? ProfessorId { get; set; }
        public ApplicationUser? Professor { get; set; }

        [Required, StringLength(20)]
        public string ClassCode { get; set; } = string.Empty;

        public ICollection<ClassEnrollment> Enrollments { get; set; } = new List<ClassEnrollment>();
        public ICollection<ClassEnrollment> ClassEnrollments { get; set; } = new List<ClassEnrollment>();
        public ICollection<AttendanceSessions> AttendanceSessions { get; set; } = new List<AttendanceSessions>();
        public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
    }
}
