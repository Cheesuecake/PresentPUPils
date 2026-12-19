using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace PresentPUPils.Tests.TestDoubles
{
    public sealed record SentEmail(string ToEmail, string Subject, string HtmlMessage);

    public class FakeEmailSender : IEmailSender
    {
        public bool ThrowOnSend { get; set; }
        public List<SentEmail> SentEmails { get; } = new();

        public Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            if (ThrowOnSend)
                throw new InvalidOperationException("Simulated SMTP failure");

            SentEmails.Add(new SentEmail(email, subject, htmlMessage));
            return Task.CompletedTask;
        }

        public void Clear() => SentEmails.Clear();
    }
}