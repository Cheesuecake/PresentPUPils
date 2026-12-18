using System.Collections.Generic;
using NUnit.Framework;
using PresentPUPils.Models;
using PresentPUPils.Services;

namespace PresentPUPils.Tests
{
    [TestFixture]
    public class AttendanceWarningTests
    {
        private WarningStatusService _warningService;

        [SetUp]
        public void Setup()
        {
            // Evaluate() does not use _context or _emailSender, so null! is safe for these unit tests
            _warningService = new WarningStatusService(null!, null!);
        }

        private static List<AttendanceRecord> BuildRecords(int present = 0, int late = 0, int absent = 0)
        {
            var records = new List<AttendanceRecord>();

            for (int i = 0; i < present; i++)
                records.Add(new AttendanceRecord { Status = "Present" });

            for (int i = 0; i < late; i++)
                records.Add(new AttendanceRecord { Status = "Late" });

            for (int i = 0; i < absent; i++)
                records.Add(new AttendanceRecord { Status = "Absent" });

            return records;
        }

        // 1. Safe / Baseline Cases
        [Test]
        public void Evaluate_WhenNoRecords_ReturnsSafeWithZeroCounts()
        {
            // Arrange
            var records = new List<AttendanceRecord>();

            // Act
            var result = _warningService.Evaluate("student-1", 10, records);

            // Assert
            Assert.That(result.StudentId, Is.EqualTo("student-1"));
            Assert.That(result.ClassSectionId, Is.EqualTo(10));
            Assert.That(result.PresentCount, Is.EqualTo(0));
            Assert.That(result.LateCount, Is.EqualTo(0));
            Assert.That(result.AbsentCount, Is.EqualTo(0));
            Assert.That(result.EffectiveAbsences, Is.EqualTo(0));
            Assert.That(result.Level, Is.EqualTo(WarningLevel.Safe));
            Assert.That(result.StatusLabel, Is.EqualTo("Safe"));
        }

        [Test]
        public void Evaluate_WhenOnlyPresentRecords_ReturnsSafe()
        {
            // Arrange
            var records = BuildRecords(present: 5);

            // Act
            var result = _warningService.Evaluate("student-1", 10, records);

            // Assert
            Assert.That(result.PresentCount, Is.EqualTo(5));
            Assert.That(result.EffectiveAbsences, Is.EqualTo(0));
            Assert.That(result.Level, Is.EqualTo(WarningLevel.Safe));
            Assert.That(result.StatusLabel, Is.EqualTo("Safe"));
        }

        // 2. Late Conversion Rule (3 Lates = 1 Absence)
        [Test]
        public void Evaluate_WhenTwoLates_DoesNotConvertToAbsence()
        {
            // Arrange
            var records = BuildRecords(late: 2);

            // Act
            var result = _warningService.Evaluate("student-1", 10, records);

            // Assert
            Assert.That(result.LateCount, Is.EqualTo(2));
            Assert.That(result.EffectiveAbsences, Is.EqualTo(0));
            Assert.That(result.Level, Is.EqualTo(WarningLevel.Safe));
        }

        [Test]
        public void Evaluate_WhenThreeLates_CountsAsOneEffectiveAbsence()
        {
            // Arrange
            var records = BuildRecords(late: 3);

            // Act
            var result = _warningService.Evaluate("student-1", 10, records);

            // Assert
            Assert.That(result.LateCount, Is.EqualTo(3));
            Assert.That(result.EffectiveAbsences, Is.EqualTo(1));
            Assert.That(result.Level, Is.EqualTo(WarningLevel.Safe));
            Assert.That(result.StatusLabel, Is.EqualTo("Safe"));
        }

        [Test]
        public void Evaluate_WhenSixLates_TriggersFirstWarning()
        {
            // Arrange
            var records = BuildRecords(late: 6); // 6 / 3 = 2 effective absences

            // Act
            var result = _warningService.Evaluate("student-1", 10, records);

            // Assert
            Assert.That(result.EffectiveAbsences, Is.EqualTo(2));
            Assert.That(result.Level, Is.EqualTo(WarningLevel.FirstWarning));
            Assert.That(result.StatusLabel, Is.EqualTo("1st Warning"));
        }

        [Test]
        public void Evaluate_WhenNineLates_TriggersSecondWarning()
        {
            // Arrange
            var records = BuildRecords(late: 9); // 9 / 3 = 3 effective absences

            // Act
            var result = _warningService.Evaluate("student-1", 10, records);

            // Assert
            Assert.That(result.EffectiveAbsences, Is.EqualTo(3));
            Assert.That(result.Level, Is.EqualTo(WarningLevel.SecondWarning));
            Assert.That(result.StatusLabel, Is.EqualTo("2nd Warning"));
        }

        // 3. Direct & Mixed Threshold Boundaries
        [TestCase(0, 0, 0, WarningLevel.Safe, "Safe")]
        [TestCase(1, 0, 1, WarningLevel.Safe, "Safe")]
        [TestCase(1, 2, 1, WarningLevel.Safe, "Safe")]          // 1 + (2/3) = 1
        [TestCase(1, 3, 2, WarningLevel.FirstWarning, "1st Warning")] // 1 + (3/3) = 2
        [TestCase(2, 0, 2, WarningLevel.FirstWarning, "1st Warning")]
        [TestCase(2, 2, 2, WarningLevel.FirstWarning, "1st Warning")] // 2 + (2/3) = 2
        [TestCase(2, 3, 3, WarningLevel.SecondWarning, "2nd Warning")] // 2 + (3/3) = 3
        [TestCase(3, 0, 3, WarningLevel.SecondWarning, "2nd Warning")]
        [TestCase(5, 4, 6, WarningLevel.SecondWarning, "2nd Warning")] // 5 + (4/3) = 6
        public void Evaluate_GivenAbsencesAndLates_ReturnsExpectedLevelAndLabel(
            int absences,
            int lates,
            int expectedEffectiveAbsences,
            WarningLevel expectedLevel,
            string expectedLabel)
        {
            // Arrange
            var records = BuildRecords(late: lates, absent: absences);

            // Act
            var result = _warningService.Evaluate("student-1", 10, records);

            // Assert
            Assert.That(result.AbsentCount, Is.EqualTo(absences));
            Assert.That(result.LateCount, Is.EqualTo(lates));
            Assert.That(result.EffectiveAbsences, Is.EqualTo(expectedEffectiveAbsences));
            Assert.That(result.Level, Is.EqualTo(expectedLevel));
            Assert.That(result.StatusLabel, Is.EqualTo(expectedLabel));
        }

        // 4. Case-Insensitivity & Unknown Status Handling
        [Test]
        public void Evaluate_StatusComparison_IsCaseInsensitive()
        {
            // Arrange
            var records = new List<AttendanceRecord>
            {
                new AttendanceRecord { Status = "present" },
                new AttendanceRecord { Status = "LATE" },
                new AttendanceRecord { Status = "aBsEnT" },
                new AttendanceRecord { Status = "absent" }
            };

            // Act
            var result = _warningService.Evaluate("student-1", 10, records);

            // Assert
            Assert.That(result.PresentCount, Is.EqualTo(1));
            Assert.That(result.LateCount, Is.EqualTo(1));
            Assert.That(result.AbsentCount, Is.EqualTo(2));
            Assert.That(result.EffectiveAbsences, Is.EqualTo(2));
            Assert.That(result.Level, Is.EqualTo(WarningLevel.FirstWarning));
        }

        [Test]
        public void Evaluate_WhenUnknownStatusExists_IgnoresItInCounts()
        {
            // Arrange
            var records = new List<AttendanceRecord>
            {
                new AttendanceRecord { Status = "Present" },
                new AttendanceRecord { Status = "Excused" }
            };

            // Act
            var result = _warningService.Evaluate("student-1", 10, records);

            // Assert
            Assert.That(result.PresentCount, Is.EqualTo(1));
            Assert.That(result.LateCount, Is.EqualTo(0));
            Assert.That(result.AbsentCount, Is.EqualTo(0));
            Assert.That(result.EffectiveAbsences, Is.EqualTo(0));
            Assert.That(result.Level, Is.EqualTo(WarningLevel.Safe));
        }
    }
}