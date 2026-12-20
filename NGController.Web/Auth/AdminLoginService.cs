namespace NGController.Web.Auth
{
    public class AdminLoginService
    {
        private readonly AdminCredentialStore store;

        public AdminLoginService(AdminCredentialStore store)
        {
            this.store = store;
        }

        /// True when an admin password has been set (config or first-time setup).
        public bool IsConfigured => store.IsConfigured;

        public bool ValidatePassword(string password) => store.Verify(password);
    }
}
