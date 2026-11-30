using System.ComponentModel.DataAnnotations;

namespace PresentPUPils.Models
{
    public class AttendanceRecord
    {
        public int Id { get; set; }

        [Required]
        public int StudentId { get; set; }
        public Student? Student { get; set; }

        public int? ClassSectionId { get; set; }
        public ClassSection? ClassSection { get; set; }

        [DataType(DataType.Date)]
        public DateTime Date { get; set; }

        [Required]
        public string Status { get; set; } = "Present"; // Present, Absent, Late, Excused

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}