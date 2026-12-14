
using PresentPUPils.Models;

namespace PresentPUPils.ViewModels
{
    public class ProfessorAttendanceFolderViewModel
    {
        public ClassSection Class { get; set; } = null!;

        public List<ApplicationUser> Students { get; set; } = new();

        public List<AttendanceSessions> AttendanceSessions { get; set; } = new();

        public Dictionary<string, AttendanceStatus> StudentStatuses { get; set; } = new();

        public string ProfessorName { get; set; } = string.Empty;

        public string SecretaryName { get; set; } = "Not assigned";
    }
}
