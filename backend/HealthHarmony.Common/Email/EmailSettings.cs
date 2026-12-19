namespace HealthHarmony.Common.Email
{
    public class EmailSettings
    {
        public const string SectionName = "Email";

        /// <summary>"Log" (default) only writes emails to the application log. "Smtp" sends real emails.</summary>
        public string Provider { get; set; } = "Log";
        public string SenderName { get; set; } = "Health Harmony";
        public string SenderAddress { get; set; } = string.Empty;
        public string SmtpHost { get; set; } = string.Empty;
        public int SmtpPort { get; set; } = 587;
        public string SmtpUser { get; set; } = string.Empty;
        public string SmtpPassword { get; set; } = string.Empty;
    }
}
