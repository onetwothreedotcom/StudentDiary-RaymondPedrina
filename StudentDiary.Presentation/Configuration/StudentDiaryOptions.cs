namespace StudentDiary.Presentation.Configuration
{
    public class StudentDiaryOptions
    {
        public const string SectionName = "StudentDiary";

        public ApplicationOptions Application { get; set; } = new();
        public SessionOptions Session { get; set; } = new();
        public SecurityOptions Security { get; set; } = new();
        public FeatureOptions Features { get; set; } = new();
        public EmailOptions Email { get; set; } = new();
        public DevelopmentOptions Development { get; set; } = new();
    }

    public class ApplicationOptions
    {
        public string Name { get; set; } = "Student Diary";
        public string Version { get; set; } = "1.0.0";
        public string Description { get; set; } = "A secure and private digital diary for students";
        public string SupportEmail { get; set; } = "support@studentdiary.com";
    }

    public class SessionOptions
    {
        public int TimeoutMinutes { get; set; } = 30;
        public string CookieName { get; set; } = "StudentDiary.Session";
        public bool RequireHttps { get; set; } = true;
    }

    public class SecurityOptions
    {
        public bool RequireHttps { get; set; } = true;
        public bool EnableCSP { get; set; } = true;
        public bool EnableHSTS { get; set; } = true;
        public int MaxLoginAttempts { get; set; } = 5;
        public int LockoutDurationMinutes { get; set; } = 15;
    }

    public class FeatureOptions
    {
        public bool EnableRegistration { get; set; } = true;
        public bool EnablePasswordReset { get; set; } = true;
        public bool EnableProfilePictures { get; set; } = true;
        public int MaxDiaryEntryLength { get; set; } = 10000;
        public int MaxDiaryEntryTitleLength { get; set; } = 200;
    }

    public class EmailOptions
    {
        public string SmtpServer { get; set; } = "localhost";
        public int SmtpPort { get; set; } = 587;
        public bool EnableSsl { get; set; } = true;
        public string FromEmail { get; set; } = "noreply@studentdiary.com";
        public string FromName { get; set; } = "Student Diary";
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
    }

    public class DevelopmentOptions
    {
        public bool EnableDetailedErrors { get; set; } = false;
        public bool EnableSensitiveDataLogging { get; set; } = false;
        public bool SeedData { get; set; } = false;
    }
}