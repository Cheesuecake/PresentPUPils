using System.ComponentModel.DataAnnotations;

namespace PresentPUPils.Models
{
    public class AttendanceRecord
    {
        public int Id { get; set; }

        public int StudentId { get; set; }
        public Student? Student { get; set; }

        [DataType(DataType.Date)]
        public DateTime Date { get; set; }

        [Required]
        public string Status { get; set; } = "Present"; // Present, Absent, Late
    }
}