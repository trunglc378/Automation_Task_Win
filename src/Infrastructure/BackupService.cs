using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Automation.Infrastructure
{
    /// <summary>
    /// M12 (FR-33): Offline backup and restore with SHA-256 integrity verification.
    /// </summary>
    public sealed class BackupService
    {
        public string CreateBackup(string sourceDirectory, string backupDirectory)
        {
            string src = Path.GetFullPath(sourceDirectory);
            string dst = Path.GetFullPath(backupDirectory);
            if (!Directory.Exists(src)) throw new DirectoryNotFoundException("Source directory not found: " + src);
            Directory.CreateDirectory(dst);

            var manifest = new StringBuilder();
            manifest.AppendLine("SATW_BACKUP_V2");
            string[] files = Directory.GetFiles(src, "*", SearchOption.AllDirectories);
            foreach (string file in files)
            {
                string rel = file.Substring(src.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string target = Path.Combine(dst, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target, true);
                manifest.AppendLine(rel + "|" + ComputeFileSha256(target));
            }

            string manifestPath = Path.Combine(dst, "backup.manifest");
            File.WriteAllText(manifestPath, manifest.ToString(), new UTF8Encoding(false));
            return manifestPath;
        }

        public bool VerifyBackup(string backupDirectory)
        {
            string dst = Path.GetFullPath(backupDirectory);
            string manifestPath = Path.Combine(dst, "backup.manifest");
            if (!File.Exists(manifestPath)) return false;

            string[] lines = File.ReadAllLines(manifestPath, Encoding.UTF8);
            if (lines.Length == 0 || lines[0] != "SATW_BACKUP_V2") return false;

            for (int i = 1; i < lines.Length; i++)
            {
                if (String.IsNullOrWhiteSpace(lines[i])) continue;
                int sep = lines[i].LastIndexOf('|');
                if (sep <= 0) return false;
                string rel = lines[i].Substring(0, sep);
                string expectedHash = lines[i].Substring(sep + 1).Trim();
                string filePath;
                try
                {
                    filePath = LocalFilePath.EnsureWithinAllowedDirectory(Path.Combine(dst, rel), dst, false);
                }
                catch (Exception)
                {
                    return false;
                }
                if (!File.Exists(filePath)) return false;
                if (!String.Equals(ComputeFileSha256(filePath), expectedHash, StringComparison.OrdinalIgnoreCase))
                    return false;
                if (filePath.EndsWith(".db", StringComparison.OrdinalIgnoreCase) &&
                    !SqliteV2Store.CheckDatabaseIntegrity(filePath))
                    return false;
            }
            return true;
        }

        public void RestoreBackup(string backupDirectory, string restoreDirectory)
        {
            if (!VerifyBackup(backupDirectory))
                throw new InvalidDataException("Backup integrity verification failed. Restore aborted.");

            string src = Path.GetFullPath(backupDirectory);
            string dst = Path.GetFullPath(restoreDirectory);
            Directory.CreateDirectory(dst);

            string[] lines = File.ReadAllLines(Path.Combine(src, "backup.manifest"), Encoding.UTF8);
            for (int i = 1; i < lines.Length; i++)
            {
                if (String.IsNullOrWhiteSpace(lines[i])) continue;
                int sep = lines[i].LastIndexOf('|');
                string rel = lines[i].Substring(0, sep);
                string from = LocalFilePath.EnsureWithinAllowedDirectory(Path.Combine(src, rel), src, false);
                string to = LocalFilePath.EnsureWithinAllowedDirectory(Path.Combine(dst, rel), dst, true);
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                File.Copy(from, to, true);
            }
        }

        private static string ComputeFileSha256(string path)
        {
            using (var sha = SHA256.Create())
            using (FileStream fs = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(fs);
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
