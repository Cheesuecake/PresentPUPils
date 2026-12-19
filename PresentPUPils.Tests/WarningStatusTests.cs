using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using PresentPUPils.Data;
using PresentPUPils.Models;
using PresentPUPils.Services;
using PresentPUPils.Tests.TestDoubles;

namespace PresentPUPils.Tests.Services
{
    [TestFixture]
    public class WarningStatusServiceTests
    {
        private ApplicationDbContext _context = null!;
        private FakeEmailSender _emailSender = null!;
        private WarningStatusService _service = null!;

        [SetUp]
        public void SetUp()
        {
            // Arrange (per-test isolated DB, fake email sender, and service)
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: $"PresentPUPilsTests_{Guid.NewGuid()}")
                .Options;

            _context = new ApplicationDbContext(options);
            _emailSender = new FakeEmailSender();
            _service = new WarningStatusService(_context, _emailSender);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        private static List<AttendanceRecord> BuildRecords(int present = 0, int late = 0, int absent = 0)
        {
            var list = new List<AttendanceRecord>();
            list.AddRange(Enumerable.Range(0, present).Select(_ => new AttendanceRecord { Status = "Present" }));
            list.AddRange(Enumerable.Range(0, late).Select(_ => new AttendanceRecord { Status = "Late" }));
            list.AddRange(Enumerable.Range(0, absent).Select(_ => new AttendanceRecord { Status = "Absent" }));
            return list;
        }

        [Test]
        public void Evaluate_WhenEmptyRecords_ReturnsSafeWithZeroCounts()
        {
            // Arrange
            var records = Array.Empty<AttendanceRecord>();

            // Act
            var status = _service.Evaluate("stu-1", 101, records);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(status.StudentId, Is.EqualTo("stu-1"));
                Assert.That(status.ClassSectionId, Is.EqualTo(101));
                Assert.That(status.PresentCount, Is.EqualTo(0));
                Assert.That(status.LateCount, Is.EqualTo(0));
                Assert.That(status.AbsentCount, Is.EqualTo(0));
                Assert.That(status.EffectiveAbsences, Is.EqualTo(0));
                Assert.That(status.Level, Is.EqualTo(WarningLevel.Safe));
                Assert.That(status.StatusLabel, Is.EqualTo("Safe"));
            });
        }

        [TestCase(0, 0, 0, WarningLevel.Safe, "Safe")]
        [TestCase(0, 2, 0, WarningLevel.Safe, "Safe")]
        [TestCase(0, 3, 1, WarningLevel.Safe, "Safe")]
        [TestCase(0, 6, 2, WarningLevel.FirstWarning, "1st Warning")]
        [TestCase(0, 9, 3, WarningLevel.SecondWarning, "2nd Warning")]
        [TestCase(1, 2, 1, WarningLevel.Safe, "Safe")]
        [TestCase(1, 3, 2, WarningLevel.FirstWarning, "1st Warning")]
        [TestCase(2, 0, 2, WarningLevel.FirstWarning, "1st Warning")]
        [TestCase(2, 2, 2, WarningLevel.FirstWarning, "1st Warning")]
        [TestCase(2, 3, 3, WarningLevel.SecondWarning, "2nd Warning")]
        [TestCase(3, 0, 3, WarningLevel.SecondWarning, "2nd Warning")]
        public void Evaluate_ThresholdAndLateRules_MatchSyllabus(
            int absent, int late, int expectedEffective, WarningLevel expectedLevel, string expectedLabel)
        {
            // Arrange
            var records = BuildRecords(present: 2, late: late, absent: absent);

            // Act
            var status = _service.Evaluate("stu-1", 101, records);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(status.EffectiveAbsences, Is.EqualTo(expectedEffective));
                Assert.That(status.Level, Is.EqualTo(expectedLevel));
                Assert.That(status.StatusLabel, Is.EqualTo(expectedLabel));
            });
        }

        [Test]
        public void Evaluate_CaseInsensitiveAndUnknownStatuses_HandledSafely()
        {
            // Arrange
            var records = new List<AttendanceRecord>
            {
                new() { Status = "present" },
                new() { Status = "LATE" },
                new() { Status = "aBsEnT" },
                new() { Status = "Excused" },
                new() { Status = "" }
            };

            // Act
            var status = _service.Evaluate("stu-1", 101, records);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(status.PresentCount, Is.EqualTo(1));
                Assert.That(status.LateCount, Is.EqualTo(1));
                Assert.That(status.AbsentCount, Is.EqualTo(1));
                Assert.That(status.EffectiveAbsences, Is.EqualTo(1));
                Assert.That(status.Level, Is.EqualTo(WarningLevel.Safe));
            });
        }

        [Test]
        public async Task RecalculateAndSaveAsync_EscalatesToFirstWarning_CreatesStatusAndSendsEmailOnce()
        {
            // Arrange
            var student = new ApplicationUser
            {
                Id = "stu-1",
                FirstName = "Juan",
                LastName = "Dela Cruz",
                Email = "juan@example.com"
            };
            var section = new ClassSection { Id = 101, SubjectName = "OOP", Section = "BSCS 3-1" };
            var otherSection = new ClassSection { Id = 202, SubjectName = "DB", Section = "BSCS 3-1" };

            _context.Users.Add(student);
            _context.ClassSections.AddRange(section, otherSection);
            _context.AttendanceRecords.AddRange(
                new AttendanceRecord { StudentId = "stu-1", Status = "Absent", AttendanceSession = new AttendanceSessions { ClassSectionId = 101 } },
                new AttendanceRecord { StudentId = "stu-1", Status = "Absent", AttendanceSession = new AttendanceSessions { ClassSectionId = 101 } },
                new AttendanceRecord { StudentId = "stu-1", Status = "Absent", AttendanceSession = new AttendanceSessions { ClassSectionId = 202 } }
            );
            await _context.SaveChangesAsync();

            // Act
            var saved = await _service.RecalculateAndSaveAsync("stu-1", 101);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(_context.AttendanceStatuses.Count(), Is.EqualTo(1));
                Assert.That(saved.Level, Is.EqualTo(WarningLevel.FirstWarning));
                Assert.That(_emailSender.SentEmails.Count, Is.EqualTo(1));
                Assert.That(_emailSender.SentEmails[0].ToEmail, Is.EqualTo("juan@example.com"));
                Assert.That(_emailSender.SentEmails[0].Subject, Does.Contain("1st Warning").And.Contain("OOP"));
                Assert.That(_emailSender.SentEmails[0].HtmlMessage, Does.Contain("Juan Dela Cruz"));
            });
        }

        [Test]
        public async Task RecalculateAndSaveAsync_WhenLevelUnchanged_DoesNotSendDuplicateEmail()
        {
            // Arrange
            _context.Users.Add(new ApplicationUser { Id = "stu-1", FirstName = "Juan", LastName = "Dela Cruz", Email = "juan@example.com" });
            _context.ClassSections.Add(new ClassSection { Id = 101, SubjectName = "OOP", Section = "BSCS 3-1" });
            _context.AttendanceStatuses.Add(new AttendanceStatus
            {
                StudentId = "stu-1",
                ClassSectionId = 101,
                Level = WarningLevel.FirstWarning,
                StatusLabel = "1st Warning"
            });
            _context.AttendanceRecords.AddRange(
                new AttendanceRecord { StudentId = "stu-1", Status = "Absent", AttendanceSession = new AttendanceSessions { ClassSectionId = 101 } },
                new AttendanceRecord { StudentId = "stu-1", Status = "Absent", AttendanceSession = new AttendanceSessions { ClassSectionId = 101 } }
            );
            await _context.SaveChangesAsync();

            // Act
            await _service.RecalculateAndSaveAsync("stu-1", 101);

            // Assert
            Assert.That(_emailSender.SentEmails, Is.Empty);
        }

        [Test]
        public async Task RecalculateAndSaveAsync_WhenStudentMissingOrNoEmail_DoesNotThrowOrSend()
        {
            // Arrange
            _context.Users.Add(new ApplicationUser { Id = "stu-2", FirstName = "Ana", LastName = "Reyes", Email = "" });
            _context.ClassSections.Add(new ClassSection { Id = 101, SubjectName = "OOP", Section = "BSCS 3-1" });
            _context.AttendanceRecords.AddRange(
                new AttendanceRecord { StudentId = "stu-2", Status = "Absent", AttendanceSession = new AttendanceSessions { ClassSectionId = 101 } },
                new AttendanceRecord { StudentId = "stu-2", Status = "Absent", AttendanceSession = new AttendanceSessions { ClassSectionId = 101 } }
            );
            await _context.SaveChangesAsync();

            // Act & Assert
            Assert.DoesNotThrowAsync(async () => await _service.RecalculateAndSaveAsync("stu-2", 101));
            Assert.That(_emailSender.SentEmails, Is.Empty);
        }
    }
}