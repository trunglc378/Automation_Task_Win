using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using Automation.Application;

namespace Automation.Infrastructure
{
    /// <summary>
    /// Durable persistence for SCR-01/04/05 batch workflow sessions in %LOCALAPPDATA%\SATW\data\.
    /// Transitions any leftover InFlight row to Unknown on reload so interrupted rows are never blindly re-run.
    /// </summary>
    public sealed class BatchSessionStore
    {
        private readonly string sessionPath;
        private readonly JavaScriptSerializer serializer = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 };

        public BatchSessionStore(string dataDirectory)
        {
            if (String.IsNullOrWhiteSpace(dataDirectory))
                throw new ArgumentException("Data directory is required.", "dataDirectory");
            string full = Path.GetFullPath(dataDirectory);
            Directory.CreateDirectory(full);
            sessionPath = Path.Combine(full, "active-batch-session.json");
        }

        public void Save(BatchSessionState session)
        {
            if (session == null) throw new ArgumentNullException("session");
            session.UpdatedUtc = DateTime.UtcNow;
            string json = serializer.Serialize(session);
            string temp = sessionPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(temp, json, new UTF8Encoding(false));
            if (File.Exists(sessionPath)) File.Delete(sessionPath);
            File.Move(temp, sessionPath);
        }

        public BatchSessionState LoadForRecovery()
        {
            if (!File.Exists(sessionPath)) return null;
            string json = File.ReadAllText(sessionPath, Encoding.UTF8);
            BatchSessionState state = serializer.Deserialize<BatchSessionState>(json);
            if (state == null || state.Rows == null) return null;

            bool changed = false;
            bool hasUnknown = false;
            bool hasPending = false;
            for (int i = 0; i < state.Rows.Count; i++)
            {
                BatchRowRecord r = state.Rows[i];
                if (r.Status == BatchRowStatus.InFlight)
                {
                    r.Status = BatchRowStatus.Unknown;
                    r.Message = "Bị gián đoạn khi đang chạy. Vui lòng kiểm tra ứng dụng đích trước khi tiếp tục.";
                    changed = true;
                }
                if (r.Status == BatchRowStatus.Unknown) hasUnknown = true;
                if (r.Status == BatchRowStatus.Pending) hasPending = true;
            }

            if (hasUnknown && state.Status != BatchSessionStatus.Review)
            {
                state.Status = BatchSessionStatus.Review;
                changed = true;
            }
            else if (state.Status == BatchSessionStatus.Running && hasPending)
            {
                state.Status = BatchSessionStatus.Paused;
                changed = true;
            }

            if (changed) Save(state);
            return state;
        }

        public void Clear()
        {
            if (File.Exists(sessionPath)) File.Delete(sessionPath);
        }
    }
}
