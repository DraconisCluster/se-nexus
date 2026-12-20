namespace NGController.Web.Auth
{
    public class AdminAuthOptions
    {
        public const string SectionName = "Admin";
        public const string CookieScheme = "NexusAdmin";

        /// Format: "{iterations}.{saltBase64}.{hashBase64}" (created by PasswordHasher.Hash)
        public string PasswordHash { get; set; } = string.Empty;
    }
}
