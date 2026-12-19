using System;
using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NUnit.Framework;
using PresentPUPils.Controllers;

namespace PresentPUPils.Tests.Controllers
{
    [TestFixture]
    public class ControllerSecurityAndRoutingTests
    {
        private Type[] _roleControllers = null!;

        [SetUp]
        public void SetUp()
        {
            // Arrange
            _roleControllers = new[]
            {
                typeof(ProfessorController),
                typeof(StudentController),
                typeof(SecretaryController)
            };
        }

        [TestCase(typeof(ProfessorController), "Professor")]
        [TestCase(typeof(StudentController), "Student")]
        [TestCase(typeof(SecretaryController), "Secretary")]
        public void RoleControllers_DeclareExpectedAuthorizeRole(Type controllerType, string expectedRole)
        {
            // Arrange
            var classAttr = controllerType
                .GetCustomAttributes<AuthorizeAttribute>(inherit: true)
                .FirstOrDefault();

            // Act
            var roles = classAttr?.Roles;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(classAttr, Is.Not.Null, $"{controllerType.Name} must have [Authorize].");
                Assert.That(roles, Is.Not.Null.And.Not.Empty,
                    $"{controllerType.Name} [Authorize] has Roles = null. Check if it uses a Policy or action-level [Authorize(Roles = ...)].");
                Assert.That(roles, Does.Contain(expectedRole));
            });
        }

        [Test]
        public void AllControllers_InheritFromController()
        {
            // Arrange
            var controllers = _roleControllers;

            // Act
            var nonControllers = controllers.Where(c => !typeof(Controller).IsAssignableFrom(c)).ToList();

            // Assert
            Assert.That(nonControllers, Is.Empty);
        }
    }
}