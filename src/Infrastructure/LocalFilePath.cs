using System;
using System.IO;

namespace Automation.Infrastructure
{
    public static class LocalFilePath
    {
        public static string Validate(string path, bool mayBeMissing = false)
        {
            if (String.IsNullOrWhiteSpace(path) || path.Length < 3 ||
                !Char.IsLetter(path[0]) || path[1] != ':' ||
                (path[2] != '\\' && path[2] != '/') || path.IndexOf(':', 2) >= 0)
                throw new IOException("A fully qualified local path is required.");

            var fullPath = Path.GetFullPath(path);
            var root = Path.GetPathRoot(fullPath);
            var drive = new DriveInfo(root);
            if (drive.DriveType != DriveType.Fixed && drive.DriveType != DriveType.Removable)
                throw new IOException("Only local drives are supported.");

            var relative = fullPath.Substring(root.Length);
            var components = relative.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
            var cursor = root;
            for (int i = 0; i < components.Length; i++)
            {
                var part = components[i];
                if (part.EndsWith(".", StringComparison.Ordinal) || part.EndsWith(" ", StringComparison.Ordinal))
                    throw new IOException("Ambiguous path component.");
                var stem = part.Split('.')[0].ToUpperInvariant();
                if (stem == "CON" || stem == "PRN" || stem == "AUX" || stem == "NUL" ||
                    stem == "CONIN$" || stem == "CONOUT$" ||
                    (stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) ||
                     stem.StartsWith("LPT", StringComparison.Ordinal)) && Char.IsDigit(stem[3])))
                    throw new IOException("Device paths are unsupported.");
                cursor = Path.Combine(cursor, part);
                FileAttributes attributes;
                try { attributes = File.GetAttributes(cursor); }
                catch (FileNotFoundException)
                {
                    if (mayBeMissing && i == components.Length - 1) return fullPath;
                    throw;
                }
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Linked locations are unsupported.");
            }

            return fullPath;
        }

        public static string EnsureWithinAllowedDirectory(string filePath, string allowedRootDirectory, bool mayBeMissing = false)
        {
            if (String.IsNullOrWhiteSpace(allowedRootDirectory))
                throw new ArgumentException("Thư mục gốc cho phép không được rỗng.", "allowedRootDirectory");
            if (String.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Đường dẫn tệp không được rỗng.", "filePath");

            string normalizedRoot = Validate(allowedRootDirectory, false);
            string rootTrimmed = normalizedRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string rootPrefix = rootTrimmed + Path.DirectorySeparatorChar;

            if (filePath.Length >= 3 &&
                Char.IsLetter(filePath[0]) && filePath[1] == ':' &&
                (filePath[2] == '\\' || filePath[2] == '/') &&
                filePath.IndexOf(':', 2) < 0)
            {
                string candidate = Path.GetFullPath(filePath);
                if (!IsWithinRoot(candidate, rootTrimmed, rootPrefix))
                    throw new UnauthorizedAccessException("Đường dẫn nằm ngoài thư mục được phép truy cập.");
            }

            string normalizedFile = Validate(filePath, mayBeMissing);
            if (!IsWithinRoot(normalizedFile, rootTrimmed, rootPrefix))
                throw new UnauthorizedAccessException("Đường dẫn nằm ngoài thư mục được phép truy cập.");

            return normalizedFile;
        }

        private static bool IsWithinRoot(string fullPath, string rootTrimmed, string rootPrefix)
        {
            return String.Equals(fullPath, rootTrimmed, StringComparison.OrdinalIgnoreCase) ||
                   fullPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase);
        }
    }
}

