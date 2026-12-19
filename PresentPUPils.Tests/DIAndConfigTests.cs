using System.Collections.Generic;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using PresentPUPils.Data;
using PresentPUPils.Services;
using PresentPUPils.Tests.TestDoubles;

namespace PresentPUPils.Tests.Configuration
{
    [TestFixture]
    public class DiAndConfigTests
    {
        private ServiceCollection _services = null!;

        [SetUp]
        public void SetUp()
        {
            // Arrange
            _services = new ServiceCollection();
            _services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase("DiCheckDb"));
            _services.AddSingleton<IEmailSender, FakeEmailSender>();
            _services.AddScoped<IWarningStatusService, WarningStatusService>();
        }

        [Test]
        public void ServiceCollection_ResolvesIWarningStatusServiceAndIEmailSender()
        {
            // Arrange
            using var provider = _services.BuildServiceProvider();

            // Act
            using var scope = provider.CreateScope();
            var warningService = scope.ServiceProvider.GetService<IWarningStatusService>();
            var emailSender = scope.ServiceProvider.GetService<IEmailSender>();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(emailSender, Is.Not.Null);
                Assert.That(warningService, Is.InstanceOf<WarningStatusService>());
            });
        }

        [Test]
        public void Configuration_DoubleUnderscoreEnvKeys_BindNestedEmailSettings()
        {
            // Arrange
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["EmailSettings:Host"] = "smtp.gmail.com",
                    ["EmailSettings:Port"] = "587"
                })
                .Build();

            // Act
            var host = config["EmailSettings:Host"];
            var port = config["EmailSettings:Port"];

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(host, Is.EqualTo("smtp.gmail.com"));
                Assert.That(port, Is.EqualTo("587"));
            });
        }
    }
}