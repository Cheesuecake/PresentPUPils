using System.ComponentModel.DataAnnotations;

namespace PresentPUPils.Models
{
    public class AttendanceSessions
    {
        public int Id { get; set; }
        public int ClassSectionId { get; set; }
        public ClassSection? ClassSection { get; set; }

        [DataType(DataType.Date)]
        public DateTime SessionDate { get; set; }
        public List<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
    }
}  