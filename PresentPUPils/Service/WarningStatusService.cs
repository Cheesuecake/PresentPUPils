using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.UI.Services;
using PresentPUPils.Data;
using PresentPUPils.Models;

namespace PresentPUPils.Services
{
    public interface IWarningStatusService
    {
        AttendanceStatus Evaluate(string studentId, int classSectionId, IEnumerable<AttendanceRecord> records);
        Task<AttendanceStatus> RecalculateAndSaveAsync(string studentId, int classSectionId);
    }

    public class WarningStatusService : IWarningStatusService
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailSender _emailSender;

        //syllabus thresholds: 3 Lates = 1 Absence; 2 Absences = 1st Warning; 3+ Absences = 2nd Warning
        private const int LatesPerAbsence = 3;
        private const int FirstWarningThreshold = 2;
        private const int SecondWarningThreshold = 3;

        public WarningStatusService(ApplicationDbContext context, IEmailSender emailSender)
        {
            _context = context;
            _emailSender = emailSender;
        }

        public AttendanceStatus Evaluate(string studentId, int classSectionId, IEnumerable<AttendanceRecord> records)
        {
            var recordList = records.ToList();

            int presentCount = recordList.Count(r => string.Equals(r.Status, "Present", StringComparison.OrdinalIgnoreCase));
            int lateCount = recordList.Count(r => string.Equals(r.Status, "Late", StringComparison.OrdinalIgnoreCase));
            int absentCount = recordList.Count(r => string.Equals(r.Status, "Absent", StringComparison.OrdinalIgnoreCase));

            int effectiveAbsences = absentCount + (lateCount / LatesPerAbsence);

            WarningLevel level;
            string label;

            if (effectiveAbsences >= SecondWarningThreshold)
            {
                level = WarningLevel.SecondWarning;
                label = "2nd Warning";
            }
            else if (effectiveAbsences >= FirstWarningThreshold)
            {
                level = WarningLevel.FirstWarning;
                label = "1st Warning";
            }
            else
            {
                level = WarningLevel.Safe;
                label = "Safe";
            }

            return new AttendanceStatus
            {
                StudentId = studentId,
                ClassSectionId = classSectionId,
                PresentCount = presentCount,
                LateCount = lateCount,
                AbsentCount = absentCount,
                EffectiveAbsences = effectiveAbsences,
                Level = level,
                StatusLabel = label,
                LastEvaluatedAt = DateTime.UtcNow
            };
        }

        public async Task<AttendanceStatus> RecalculateAndSaveAsync(string studentId, int classSectionId)
        {
            var records = await _context.AttendanceRecords.Include(r => r.AttendanceSession).Where(r => r.StudentId == studentId && r.AttendanceSession != null && r.AttendanceSession.ClassSectionId == classSectionId).ToListAsync();

            var evaluated = Evaluate(studentId, classSectionId, records);

            var existing = await _context.AttendanceStatuses.FirstOrDefaultAsync(s => s.StudentId == studentId && s.ClassSectionId == classSectionId);

            WarningLevel previousLevel = existing?.Level ?? WarningLevel.Safe;

            if (existing == null)
            {
                _context.AttendanceStatuses.Add(evaluated);
                existing = evaluated;
            }
            else
            {
                existing.PresentCount = evaluated.PresentCount;
                existing.LateCount = evaluated.LateCount;
                existing.AbsentCount = evaluated.AbsentCount;
                existing.EffectiveAbsences = evaluated.EffectiveAbsences;
                existing.Level = evaluated.Level;
                existing.StatusLabel = evaluated.StatusLabel;
                existing.LastEvaluatedAt = evaluated.LastEvaluatedAt;
            }

            await _context.SaveChangesAsync();

            if (existing.Level > previousLevel && existing.Level != WarningLevel.Safe)
            {
                await SendWarningNotificationAsync(existing);
            }

            return existing;
        }

            private async Task SendWarningNotificationAsync(AttendanceStatus status)
        {
            var student = await _context.Users.FindAsync(status.StudentId);
            var classSection = await _context.ClassSections.FindAsync(status.ClassSectionId);

            if (student == null || string.IsNullOrWhiteSpace(student.Email) || classSection == null)
            {
                return;
            }

            string subject = $"[Present PUPils] Attendance Alert: {status.StatusLabel} in {classSection.SubjectName} ({classSection.Section})";
            string body = $@"
                <p>Hello {student.FirstName} {student.LastName},</p>
                <p>Your attendance status for <strong>{classSection.SubjectName} ({classSection.Section})</strong> has been updated to: <strong>{status.StatusLabel}</strong>.</p>
                <ul>
                    <li><strong>Present:</strong> {status.PresentCount}</li>
                    <li><strong>Late:</strong> {status.LateCount}</li>
                    <li><strong>Absent:</strong> {status.AbsentCount}</li>
                    <li><strong>Effective Absences:</strong> {status.EffectiveAbsences}</li>
                </ul>
                <p>Please coordinate with your professor or class secretary if you have any questions regarding your attendance records.</p>";

            await _emailSender.SendEmailAsync(student.Email, subject, body);
        }
    }
}