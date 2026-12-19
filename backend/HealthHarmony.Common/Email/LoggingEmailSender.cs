using Microsoft.Extensions.Logging;

namespace HealthHarmony.Common.Email
{
    /// <summary>
    /// Default sender for development, tests and agent sandboxes: never sends anything,
    /// only writes the message to the application log.
    /// </summary>
    public class LoggingEmailSender : IEmailSender
    {
        private readonly ILogger<LoggingEmailSender> _logger;

        public LoggingEmailSender(ILogger<LoggingEmailSender> logger)
        {
            _logger = logger;
        }

        public Task SendAsync(string receiverName, string receiverEmail, string subject, string htmlBody)
        {
            _logger.LogInformation("Email (not sent) to {ReceiverName} <{ReceiverEmail}>, subject: {Subject}, body: {Body}",
                receiverName, receiverEmail, subject, htmlBody);
            return Task.CompletedTask;
        }
    }
}
