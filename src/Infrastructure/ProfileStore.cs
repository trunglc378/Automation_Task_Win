using System;
using System.Globalization;
using System.IO;
using System.Text;
using Automation.Domain;

namespace Automation.Infrastructure
{
    /// <summary>
    /// M12 (FR-21): Stores per-Windows-user SATW profile configuration offline.
    /// Defaults to OnlineEnabled = false and ApiBudgetLimit = 0.
    /// </summary>
    public sealed class ProfileStore
    {
        private readonly string configPath;

        public ProfileStore(string profileDirectory)
        {
            if (String.IsNullOrWhiteSpace(profileDirectory))
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                profileDirectory = Path.Combine(localAppData, "SATW");
            }
            string fullDir = Path.GetFullPath(profileDirectory);
            Directory.CreateDirectory(fullDir);
            configPath = Path.Combine(fullDir, "profile.cfg");
        }

        public UserProfileConfig Load()
        {
            var cfg = new UserProfileConfig { DataDirectory = Path.GetDirectoryName(configPath) };
            if (!File.Exists(configPath)) return cfg;

            foreach (string line in File.ReadAllLines(configPath, Encoding.UTF8))
            {
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim();
                string val = line.Substring(eq + 1).Trim();
                if (key == "ProfileName") cfg.ProfileName = val;
                else if (key == "OnlineEnabled") cfg.OnlineEnabled = String.Equals(val, "true", StringComparison.OrdinalIgnoreCase);
                else if (key == "ApiBudgetLimit")
                {
                    decimal d;
                    if (Decimal.TryParse(val, NumberStyles.Number, CultureInfo.InvariantCulture, out d) && d >= 0m)
                        cfg.ApiBudgetLimit = d;
                }
                else if (key == "EmergencyStopHotkey") cfg.EmergencyStopHotkey = val;
                else if (key == "Language") cfg.Language = val;
            }
            return cfg;
        }

        public void Save(UserProfileConfig config)
        {
            if (config == null) throw new ArgumentNullException("config");
            if (config.ApiBudgetLimit < 0m)
                throw new ArgumentOutOfRangeException("config", "API budget cannot be negative.");

            var sb = new StringBuilder();
            sb.AppendLine("ProfileName=" + (config.ProfileName ?? Environment.UserName));
            sb.AppendLine("OnlineEnabled=" + (config.OnlineEnabled ? "true" : "false"));
            sb.AppendLine("ApiBudgetLimit=" + config.ApiBudgetLimit.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("EmergencyStopHotkey=" + (config.EmergencyStopHotkey ?? "Ctrl+Shift+Escape"));
            sb.AppendLine("Language=" + (config.Language ?? "vi-VN"));

            string temp = configPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(temp, sb.ToString(), new UTF8Encoding(false));
            if (File.Exists(configPath)) File.Delete(configPath);
            File.Move(temp, configPath);
        }
    }
}
