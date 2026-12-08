using System.ComponentModel.DataAnnotations;

namespace PresentPUPils.Models
{
    public enum WarningLevel
    {
        Safe = 0,
        FirstWarning = 1,
        SecondWarning = 2
    }

    public class AttendanceStatus
    {
        public int Id { get; set; }

        [Required]
        public string StudentId { get; set; } = string.Empty;
        public ApplicationUser? Student { get; set; }

        public int ClassSectionId { get; set; }
        public ClassSection? ClassSection { get; set; }

        public int PresentCount { get; set; }
        public int LateCount { get; set; }
        public int AbsentCount { get; set; }
        public int EffectiveAbsences { get; set; }

        public WarningLevel Level { get; set; } = WarningLevel.Safe;

        [Required]
        [MaxLength(50)]
        public string StatusLabel { get; set; } = "Safe";

        public DateTime LastEvaluatedAt { get; set; } = DateTime.UtcNow;
    }
}