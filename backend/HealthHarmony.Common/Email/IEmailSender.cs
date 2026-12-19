namespace HealthHarmony.Common.Email
{
    public interface IEmailSender
    {
        Task SendAsync(string receiverName, string receiverEmail, string subject, string htmlBody);
    }
}
