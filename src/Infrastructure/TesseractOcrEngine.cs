using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application.Ports;

namespace Automation.Infrastructure
{
    /// <summary>
    /// M06 (TD-03): Real local Tesseract OCR engine invoking tesseract.exe via Process stdout.
    /// Never fakes OCR output when tesseract.exe or tessdata is missing.
    /// </summary>
    public sealed class TesseractOcrEngine : IOcrEngine
    {
        public const string DefaultLanguage = "vie+eng";
        public const int DefaultTimeoutMs = 30000;

        private readonly string configuredExecutablePath;
        private readonly string configuredTessdataDirectory;
        private readonly int timeoutMs;

        public TesseractOcrEngine(string tesseractExePath = null, string tessdataDirectory = null, int timeoutMs = DefaultTimeoutMs)
        {
            if (timeoutMs <= 0)
                throw new ArgumentOutOfRangeException("timeoutMs", "Thời gian chờ OCR phải lớn hơn 0 ms.");

            this.configuredExecutablePath = String.IsNullOrWhiteSpace(tesseractExePath) ? null : tesseractExePath.Trim();
            this.configuredTessdataDirectory = String.IsNullOrWhiteSpace(tessdataDirectory) ? null : tessdataDirectory.Trim();
            this.timeoutMs = timeoutMs;
        }

        public string ResolveExecutablePath()
        {
            if (!String.IsNullOrEmpty(configuredExecutablePath))
            {
                string explicitPath = Path.GetFullPath(configuredExecutablePath);
                if (!File.Exists(explicitPath))
                {
                    throw new FileNotFoundException(
                        "Không tìm thấy tesseract.exe tại đường dẫn đã cấu hình: " + explicitPath,
                        explicitPath);
                }
                return explicitPath;
            }

            string envPath = Environment.GetEnvironmentVariable("TESSERACT_EXE");
            if (String.IsNullOrWhiteSpace(envPath))
                envPath = Environment.GetEnvironmentVariable("TESSERACT_PATH");
            if (!String.IsNullOrWhiteSpace(envPath))
            {
                string trimmed = envPath.Trim();
                if (File.Exists(trimmed)) return Path.GetFullPath(trimmed);
                string combined = Path.Combine(trimmed, "tesseract.exe");
                if (File.Exists(combined)) return Path.GetFullPath(combined);
            }

            var candidates = new List<string>();
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            if (!String.IsNullOrEmpty(baseDir))
            {
                candidates.Add(Path.Combine(baseDir, "tesseract.exe"));
                candidates.Add(Path.Combine(baseDir, "tools", "tesseract", "tesseract.exe"));
            }

            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            if (!String.IsNullOrEmpty(programFiles))
                candidates.Add(Path.Combine(programFiles, "Tesseract-OCR", "tesseract.exe"));

            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if (!String.IsNullOrEmpty(programFilesX86))
                candidates.Add(Path.Combine(programFilesX86, "Tesseract-OCR", "tesseract.exe"));

            for (int i = 0; i < candidates.Count; i++)
            {
                if (File.Exists(candidates[i]))
                    return Path.GetFullPath(candidates[i]);
            }

            string pathEnv = Environment.GetEnvironmentVariable("PATH");
            if (!String.IsNullOrEmpty(pathEnv))
            {
                string[] dirs = pathEnv.Split(Path.PathSeparator);
                for (int i = 0; i < dirs.Length; i++)
                {
                    string dir = dirs[i] != null ? dirs[i].Trim().Trim('"') : "";
                    if (String.IsNullOrEmpty(dir)) continue;
                    string candidate = Path.Combine(dir, "tesseract.exe");
                    if (File.Exists(candidate))
                        return Path.GetFullPath(candidate);
                }
            }

            throw new FileNotFoundException(
                "Không tìm thấy tệp thực thi tesseract.exe cục bộ. Vui lòng cài đặt Tesseract OCR hoặc cấu hình đường dẫn tesseract.exe.",
                "tesseract.exe");
        }

        public string ResolveTessdataDirectory(string executablePath, string language)
        {
            string effectiveLang = NormalizeLanguage(language);
            string resolvedDir = null;

            if (!String.IsNullOrEmpty(configuredTessdataDirectory))
            {
                resolvedDir = Path.GetFullPath(configuredTessdataDirectory);
            }
            else
            {
                string envTessdata = Environment.GetEnvironmentVariable("TESSDATA_PREFIX");
                if (!String.IsNullOrWhiteSpace(envTessdata))
                {
                    string trimmed = envTessdata.Trim().Trim('"');
                    string nested = Path.Combine(trimmed, "tessdata");
                    resolvedDir = Directory.Exists(nested) ? Path.GetFullPath(nested) : Path.GetFullPath(trimmed);
                }
                else if (!String.IsNullOrEmpty(executablePath))
                {
                    string exeDir = Path.GetDirectoryName(executablePath);
                    if (!String.IsNullOrEmpty(exeDir))
                        resolvedDir = Path.Combine(exeDir, "tessdata");
                }
            }

            if (String.IsNullOrEmpty(resolvedDir) || !Directory.Exists(resolvedDir))
            {
                throw new InvalidOperationException(
                    "Không tìm thấy thư mục tessdata của Tesseract OCR. Vui lòng cài đặt gói ngôn ngữ (vie.traineddata, eng.traineddata) hoặc cấu hình TESSDATA_PREFIX.");
            }

            string[] langTokens = effectiveLang.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < langTokens.Length; i++)
            {
                string trainedDataPath = Path.Combine(resolvedDir, langTokens[i] + ".traineddata");
                if (!File.Exists(trainedDataPath))
                {
                    throw new FileNotFoundException(
                        "Thiếu tệp dữ liệu ngôn ngữ OCR trong tessdata: " + langTokens[i] + ".traineddata (thư mục: " + resolvedDir + ").",
                        trainedDataPath);
                }
            }

            return resolvedDir;
        }

        public Task<string> RecognizeAsync(byte[] image, string language, CancellationToken ct)
        {
            if (image == null || image.Length == 0)
                throw new ArgumentException("Dữ liệu ảnh đầu vào cho OCR không được rỗng.", "image");

            ct.ThrowIfCancellationRequested();

            string effectiveLang = NormalizeLanguage(language);
            string exePath = ResolveExecutablePath();
            string tessdataDir = ResolveTessdataDirectory(exePath, effectiveLang);

            return Task.Run<string>(delegate
            {
                ct.ThrowIfCancellationRequested();
                string tempImagePath = Path.Combine(Path.GetTempPath(), "satw_ocr_" + Guid.NewGuid().ToString("N") + ".png");
                try
                {
                    File.WriteAllBytes(tempImagePath, image);
                    return ExecuteTesseract(exePath, tessdataDir, tempImagePath, effectiveLang, ct);
                }
                finally
                {
                    try
                    {
                        if (File.Exists(tempImagePath))
                            File.Delete(tempImagePath);
                    }
                    catch (IOException)
                    {
                    }
                    catch (UnauthorizedAccessException)
                    {
                    }
                }
            }, ct);
        }

        private string ExecuteTesseract(string exePath, string tessdataDir, string imagePath, string language, CancellationToken ct)
        {
            string safeTessdataDir = tessdataDir.TrimEnd('\\', '/');
            var startInfo = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = "\"" + imagePath + "\" stdout -l " + language + " --tessdata-dir \"" + safeTessdataDir + "\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            using (var process = new Process { StartInfo = startInfo })
            {
                try
                {
                    if (!process.Start())
                        throw new InvalidOperationException("Không thể khởi chạy tiến trình tesseract.exe.");
                }
                catch (System.ComponentModel.Win32Exception ex)
                {
                    throw new InvalidOperationException("Không thể khởi chạy tesseract.exe: " + ex.Message, ex);
                }

                Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
                Task<string> stderrTask = process.StandardError.ReadToEndAsync();

                var stopwatch = Stopwatch.StartNew();
                while (!process.HasExited)
                {
                    if (ct.IsCancellationRequested)
                    {
                        TryKill(process);
                        ct.ThrowIfCancellationRequested();
                    }

                    if (stopwatch.ElapsedMilliseconds >= timeoutMs)
                    {
                        TryKill(process);
                        throw new InvalidOperationException(
                            "Tesseract OCR vượt quá thời gian chờ (" + timeoutMs + " ms).");
                    }

                    process.WaitForExit(50);
                }

                string stdout = stdoutTask.GetAwaiter().GetResult();
                string stderr = stderrTask.GetAwaiter().GetResult();

                if (process.ExitCode != 0)
                {
                    string detail = String.IsNullOrWhiteSpace(stderr) ? "Không có chi tiết lỗi." : stderr.Trim();
                    throw new InvalidOperationException(
                        "Tesseract OCR thất bại (mã thoát " + process.ExitCode + "): " + detail);
                }

                return stdout != null ? stdout.Trim() : "";
            }
        }

        private static string NormalizeLanguage(string language)
        {
            string effective = String.IsNullOrWhiteSpace(language) ? DefaultLanguage : language.Trim();
            for (int i = 0; i < effective.Length; i++)
            {
                char ch = effective[i];
                bool valid = (ch >= 'a' && ch <= 'z') ||
                             (ch >= 'A' && ch <= 'Z') ||
                             (ch >= '0' && ch <= '9') ||
                             ch == '+' || ch == '_' || ch == '-';
                if (!valid)
                    throw new ArgumentException("Mã ngôn ngữ OCR không hợp lệ: " + effective, "language");
            }
            return effective;
        }

        private static void TryKill(Process process)
        {
            try
            {
                if (!process.HasExited)
                    process.Kill();
            }
            catch (InvalidOperationException)
            {
            }
            catch (System.ComponentModel.Win32Exception)
            {
            }
        }
    }
}
