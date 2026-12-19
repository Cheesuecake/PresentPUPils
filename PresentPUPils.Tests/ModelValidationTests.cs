using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using NUnit.Framework;
using PresentPUPils.Models;

namespace PresentPUPils.Tests.Models
{
    [TestFixture]
    public class ModelValidationTests
    {
        private static IList<ValidationResult> Validate(object model)
        {
            var results = new List<ValidationResult>();
            var ctx = new ValidationContext(model);
            Validator.TryValidateObject(model, ctx, results, validateAllProperties: true);
            return results;
        }

        [SetUp]
        public void SetUp()
        {
            // Arrange (hook ready for shared model test fixtures)
        }

        [Test]
        public void ClassSection_MissingRequiredFields_FailsValidation()
        {
            // Arrange
            var section = new ClassSection();

            // Act
            var results = Validate(section);

            // Assert
            Assert.That(results, Is.Not.Empty);
        }

        [Test]
        public void AttendanceRecord_ValidStatus_PassesValidation()
        {
            // Arrange
            var record = new AttendanceRecord
            {
                StudentId = "stu-1",
                Status = "Present"
            };

            // Act
            var results = Validate(record);

            // Assert
            Assert.That(results, Is.Empty);
        }
    }
}