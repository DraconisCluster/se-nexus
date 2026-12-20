using System;
using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace NGController.Web.Auth
{
    /// Holds the admin password hash. Config value wins if valid; otherwise the hash saved by first-time setup is used.
    public class AdminCredentialStore
    {
        private const string FileName = "admin-credentials.json";

        private readonly AdminAuthOptions options;
        private readonly PasswordHasher hasher;
        private readonly string filePath;
        private readonly object sync = new object();

        public AdminCredentialStore(IOptions<AdminAuthOptions> options, PasswordHasher hasher, IHostEnvironment env)
        {
            this.options = options.Value;
            this.hasher = hasher;
            filePath = Path.Combine(env.ContentRootPath, FileName);
        }

        public string CurrentHash
        {
            get
            {
                if (PasswordHasher.IsValidHash(options.PasswordHash))
                    return options.PasswordHash;

                lock (sync)
                {
                    if (!File.Exists(filePath))
                        return null;

                    var saved = JsonSerializer.Deserialize<SavedCredentials>(File.ReadAllText(filePath));
                    return PasswordHasher.IsValidHash(saved?.PasswordHash) ? saved.PasswordHash : null;
                }
            }
        }

        public bool IsConfigured => CurrentHash != null;

        public bool Verify(string password) => hasher.Verify(password, CurrentHash);

        /// Saves a new password hash from first-time setup. Refuses to overwrite once configured.
        public void SetPassword(string password)
        {
            if (IsConfigured)
                throw new InvalidOperationException("Admin password is already configured.");

            var json = JsonSerializer.Serialize(new SavedCredentials { PasswordHash = hasher.Hash(password) });
            lock (sync)
            {
                File.WriteAllText(filePath, json);
            }
        }

        private class SavedCredentials
        {
            public string PasswordHash { get; set; }
        }
    }
}
