using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Automation.Domain;

namespace Automation.Infrastructure
{
    /// <summary>
    /// Persistent SQLite v2 store (user_version = 2) for knowledge_entry, personal_task,
    /// task_run, report_draft, and report_source using winsqlite3.dll (Cdecl).
    /// </summary>
    public sealed class SqliteV2Store
    {
        private readonly string databasePath;

        public SqliteV2Store(string databasePath)
        {
            if (String.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("A database path is required.", "databasePath");

            this.databasePath = LocalFilePath.Validate(databasePath, false);
            using (Database db = OpenDatabase(false))
            {
                string version = db.QueryScalar("PRAGMA user_version;");
                if (version != "2")
                    throw new InvalidOperationException("SQLite v2 store requires user_version = 2, found: " + (version ?? "null"));
            }
        }

        public void SaveKnowledgeEntry(KnowledgeEntry entry)
        {
            if (entry == null)
                throw new ArgumentNullException("entry");
            if (String.IsNullOrWhiteSpace(entry.QuestionKey))
                throw new ArgumentException("QuestionKey is required.", "entry");
            if (String.IsNullOrWhiteSpace(entry.SourceRef))
                throw new ArgumentException("SourceRef is required.", "entry");
            if (entry.Revision <= 0)
                throw new ArgumentOutOfRangeException("entry", "Revision must be greater than zero.");

            using (Database db = OpenDatabase(false))
            {
                db.Begin();
                db.Execute(
                    "INSERT OR REPLACE INTO knowledge_entry(question_key, source_ref, revision, answer, verified) " +
                    "VALUES (?,?,?,?,?)",
                    new object[]
                    {
                        entry.QuestionKey,
                        entry.SourceRef,
                        entry.Revision,
                        entry.Answer ?? "",
                        entry.Verified ? 1 : 0
                    });
                db.Commit();
            }
        }

        public IReadOnlyList<KnowledgeEntry> GetKnowledgeEntries(string questionKey)
        {
            if (String.IsNullOrWhiteSpace(questionKey))
                return new List<KnowledgeEntry>();

            var items = new List<KnowledgeEntry>();
            using (Database db = OpenDatabase(true))
            {
                db.Query(
                    "SELECT question_key, source_ref, revision, answer, verified " +
                    "FROM knowledge_entry WHERE question_key = ? ORDER BY revision ASC, source_ref ASC",
                    delegate(IntPtr stmt)
                    {
                        items.Add(new KnowledgeEntry
                        {
                            QuestionKey = Database.ColumnText(stmt, 0),
                            SourceRef = Database.ColumnText(stmt, 1),
                            Revision = Database.ColumnInt(stmt, 2),
                            Answer = Database.ColumnText(stmt, 3) ?? "",
                            Verified = Database.ColumnInt(stmt, 4) != 0
                        });
                    },
                    new object[] { questionKey });
            }
            return items;
        }

        public void SavePersonalTask(PersonalTask task)
        {
            if (task == null)
                throw new ArgumentNullException("task");
            if (String.IsNullOrWhiteSpace(task.Id))
                throw new ArgumentException("Task Id is required.", "task");
            if (String.IsNullOrWhiteSpace(task.Title))
                throw new ArgumentException("Task Title is required.", "task");

            string workflowId = String.IsNullOrWhiteSpace(task.WorkflowId) ? null : task.WorkflowId;
            string dueAt = task.DueAtUtc.HasValue
                ? task.DueAtUtc.Value.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)
                : null;
            string triggerKind = task.TriggerKind.ToString().ToUpperInvariant();
            string triggerValue = String.IsNullOrWhiteSpace(task.TriggerValue) ? null : task.TriggerValue;

            using (Database db = OpenDatabase(false))
            {
                db.Begin();
                db.Execute(
                    "INSERT OR REPLACE INTO personal_task(id, workflow_id, title, due_at, trigger_kind, trigger_value, needs_ui) " +
                    "VALUES (?,?,?,?,?,?,?)",
                    new object[]
                    {
                        task.Id,
                        workflowId,
                        task.Title,
                        dueAt,
                        triggerKind,
                        triggerValue,
                        task.NeedsUi ? 1 : 0
                    });
                db.Commit();
            }
        }

        public bool RecordTaskRun(string taskId, string occurrence, string runId)
        {
            if (String.IsNullOrWhiteSpace(taskId))
                throw new ArgumentException("taskId is required.", "taskId");
            if (String.IsNullOrWhiteSpace(occurrence))
                throw new ArgumentException("occurrence is required.", "occurrence");
            if (String.IsNullOrWhiteSpace(runId))
                throw new ArgumentException("runId is required.", "runId");

            using (Database db = OpenDatabase(false))
            {
                db.Begin();
                bool exists = false;
                db.Query(
                    "SELECT 1 FROM task_run WHERE task_id = ? AND occurrence = ? LIMIT 1",
                    delegate(IntPtr stmt) { exists = true; },
                    new object[] { taskId, occurrence });

                if (exists)
                {
                    db.Rollback();
                    return false;
                }

                db.Execute(
                    "INSERT INTO task_run(task_id, occurrence, run_id) VALUES (?,?,?)",
                    new object[] { taskId, occurrence, runId });
                db.Commit();
                return true;
            }
        }

        public IReadOnlyList<PersonalTask> ListPersonalTasks()
        {
            var tasks = new List<PersonalTask>();
            using (Database db = OpenDatabase(true))
            {
                db.Query(
                    "SELECT id, workflow_id, title, due_at, trigger_kind, trigger_value, needs_ui " +
                    "FROM personal_task ORDER BY due_at ASC, id ASC",
                    delegate(IntPtr stmt)
                    {
                        string dueRaw = Database.ColumnText(stmt, 3);
                        DateTime? dueAt = null;
                        if (!String.IsNullOrWhiteSpace(dueRaw))
                        {
                            DateTime parsed;
                            if (DateTime.TryParse(dueRaw, CultureInfo.InvariantCulture,
                                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out parsed))
                            {
                                dueAt = parsed;
                            }
                        }

                        string kindRaw = Database.ColumnText(stmt, 4) ?? "MANUAL";
                        TriggerKind kind = (TriggerKind)Enum.Parse(typeof(TriggerKind), kindRaw, true);

                        tasks.Add(new PersonalTask
                        {
                            Id = Database.ColumnText(stmt, 0),
                            WorkflowId = Database.ColumnText(stmt, 1),
                            Title = Database.ColumnText(stmt, 2),
                            DueAtUtc = dueAt,
                            TriggerKind = kind,
                            TriggerValue = Database.ColumnText(stmt, 5),
                            NeedsUi = Database.ColumnInt(stmt, 6) != 0
                        });
                    },
                    null);
            }
            return tasks;
        }

        public void SaveReportDraft(ReportDraft draft)
        {
            if (draft == null)
                throw new ArgumentNullException("draft");
            if (String.IsNullOrWhiteSpace(draft.Id))
                throw new ArgumentException("Draft Id is required.", "draft");

            using (Database db = OpenDatabase(false))
            {
                db.Begin();
                db.Execute(
                    "INSERT OR REPLACE INTO report_draft(id, period_key, unit, template_version) VALUES (?,?,?,?)",
                    new object[]
                    {
                        draft.Id,
                        draft.PeriodKey ?? "",
                        draft.Unit ?? "",
                        draft.TemplateVersion ?? ""
                    });

                db.Execute("DELETE FROM report_source WHERE draft_id = ?", new object[] { draft.Id });

                if (draft.Sources != null)
                {
                    for (int i = 0; i < draft.Sources.Count; i++)
                    {
                        ReportMetricRow src = draft.Sources[i];
                        if (src == null) continue;
                        db.Execute(
                            "INSERT INTO report_source(draft_id, source_key, record_id, metric) VALUES (?,?,?,?)",
                            new object[]
                            {
                                draft.Id,
                                src.SourceKey ?? "",
                                src.RecordId ?? "",
                                src.Metric ?? ""
                            });
                    }
                }

                db.Commit();
            }
        }

        public bool CheckIntegrity()
        {
            return CheckDatabaseIntegrity(databasePath);
        }

        public static bool CheckDatabaseIntegrity(string databasePath)
        {
            if (String.IsNullOrWhiteSpace(databasePath) || !File.Exists(databasePath))
                return false;

            try
            {
                string fullPath = LocalFilePath.Validate(databasePath, false);
                using (var db = new Database(fullPath, true))
                {
                    var results = new List<string>();
                    db.Query("PRAGMA integrity_check;", delegate(IntPtr stmt)
                    {
                        results.Add(Database.ColumnText(stmt, 0) ?? "");
                    }, null);

                    return results.Count == 1 &&
                        String.Equals(results[0].Trim(), "ok", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        private Database OpenDatabase(bool readOnly)
        {
            return new Database(databasePath, readOnly);
        }

        private sealed class Database : IDisposable
        {
            private const int SQLITE_OK = 0;
            private const int SQLITE_ROW = 100;
            private const int SQLITE_DONE = 101;
            private const int SQLITE_OPEN_READONLY = 0x00000001;
            private const int SQLITE_OPEN_READWRITE = 0x00000002;
            private static readonly IntPtr Transient = new IntPtr(-1);

            private IntPtr connection;

            public Database(string filename, bool readOnly)
            {
                int flags = readOnly ? SQLITE_OPEN_READONLY : SQLITE_OPEN_READWRITE;
                int rc = Native.Open(Utf8Z(filename), out connection, flags, IntPtr.Zero);
                try
                {
                    Check(rc);
                    Check(Native.BusyTimeout(connection, 5000));
                    if (!readOnly)
                        ExecuteScript("PRAGMA foreign_keys = ON;");
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            public void Begin()
            {
                ExecuteScript("BEGIN IMMEDIATE;");
            }

            public void Commit()
            {
                ExecuteScript("COMMIT;");
            }

            public void Rollback()
            {
                ExecuteScript("ROLLBACK;");
            }

            public void ExecuteScript(string sql)
            {
                Check(Native.Exec(connection, Utf8Z(sql), IntPtr.Zero, IntPtr.Zero, IntPtr.Zero));
            }

            public string QueryScalar(string sql)
            {
                string result = null;
                Query(sql, delegate(IntPtr stmt) { result = ColumnText(stmt, 0); }, null);
                return result;
            }

            public int Execute(string sql, object[] values)
            {
                Query(sql, null, values);
                return Native.Changes(connection);
            }

            public void Query(string sql, Action<IntPtr> onRow, object[] values)
            {
                IntPtr stmt;
                Check(Native.Prepare(connection, Utf8Z(sql), -1, out stmt, IntPtr.Zero));
                try
                {
                    if (values != null)
                    {
                        for (int i = 0; i < values.Length; i++)
                        {
                            object val = values[i];
                            if (val == null)
                            {
                                Check(Native.BindNull(stmt, i + 1));
                            }
                            else if (val is int)
                            {
                                Check(Native.BindInt(stmt, i + 1, (int)val));
                            }
                            else
                            {
                                byte[] bytes = Utf8Z(Convert.ToString(val, CultureInfo.InvariantCulture));
                                Check(Native.BindText(stmt, i + 1, bytes, bytes.Length - 1, Transient));
                            }
                        }
                    }

                    int rc;
                    while ((rc = Native.Step(stmt)) == SQLITE_ROW)
                    {
                        if (onRow != null)
                            onRow(stmt);
                    }

                    if (rc != SQLITE_DONE)
                        Check(rc);
                }
                finally
                {
                    Native.Finalize(stmt);
                }
            }

            public static string ColumnText(IntPtr stmt, int index)
            {
                IntPtr ptr = Native.ColumnText(stmt, index);
                if (ptr == IntPtr.Zero) return null;
                int bytes = Native.ColumnBytes(stmt, index);
                byte[] buf = new byte[bytes];
                if (bytes > 0) Marshal.Copy(ptr, buf, 0, bytes);
                return Encoding.UTF8.GetString(buf);
            }

            public static int ColumnInt(IntPtr stmt, int index)
            {
                return Native.ColumnInt(stmt, index);
            }

            private void Check(int rc)
            {
                if (rc == SQLITE_OK) return;
                IntPtr errPtr = connection == IntPtr.Zero ? IntPtr.Zero : Native.ErrorMessage(connection);
                string msg = "No database connection.";
                if (errPtr != IntPtr.Zero)
                {
                    int len = 0;
                    while (Marshal.ReadByte(errPtr, len) != 0) len++;
                    byte[] buf = new byte[len];
                    if (len > 0) Marshal.Copy(errPtr, buf, 0, len);
                    msg = Encoding.UTF8.GetString(buf);
                }
                throw new IOException("SQLite error " + rc.ToString(CultureInfo.InvariantCulture) + ": " + msg);
            }

            private static byte[] Utf8Z(string text)
            {
                byte[] raw = Encoding.UTF8.GetBytes(text ?? "");
                byte[] z = new byte[raw.Length + 1];
                Buffer.BlockCopy(raw, 0, z, 0, raw.Length);
                return z;
            }

            public void Dispose()
            {
                if (connection == IntPtr.Zero) return;
                Native.Close(connection);
                connection = IntPtr.Zero;
            }
        }

        private static class Native
        {
            private const string Library = "winsqlite3.dll";

            [DllImport(Library, EntryPoint = "sqlite3_open_v2", CallingConvention = CallingConvention.Cdecl)]
            internal static extern int Open(byte[] filename, out IntPtr database, int flags, IntPtr vfs);

            [DllImport(Library, EntryPoint = "sqlite3_close", CallingConvention = CallingConvention.Cdecl)]
            internal static extern int Close(IntPtr database);

            [DllImport(Library, EntryPoint = "sqlite3_busy_timeout", CallingConvention = CallingConvention.Cdecl)]
            internal static extern int BusyTimeout(IntPtr database, int milliseconds);

            [DllImport(Library, EntryPoint = "sqlite3_exec", CallingConvention = CallingConvention.Cdecl)]
            internal static extern int Exec(IntPtr database, byte[] sql, IntPtr callback, IntPtr context, IntPtr error);

            [DllImport(Library, EntryPoint = "sqlite3_prepare_v2", CallingConvention = CallingConvention.Cdecl)]
            internal static extern int Prepare(IntPtr database, byte[] sql, int length, out IntPtr statement, IntPtr tail);

            [DllImport(Library, EntryPoint = "sqlite3_bind_null", CallingConvention = CallingConvention.Cdecl)]
            internal static extern int BindNull(IntPtr statement, int index);

            [DllImport(Library, EntryPoint = "sqlite3_bind_int", CallingConvention = CallingConvention.Cdecl)]
            internal static extern int BindInt(IntPtr statement, int index, int value);

            [DllImport(Library, EntryPoint = "sqlite3_bind_text", CallingConvention = CallingConvention.Cdecl)]
            internal static extern int BindText(IntPtr statement, int index, byte[] value, int length, IntPtr lifetime);

            [DllImport(Library, EntryPoint = "sqlite3_step", CallingConvention = CallingConvention.Cdecl)]
            internal static extern int Step(IntPtr statement);

            [DllImport(Library, EntryPoint = "sqlite3_finalize", CallingConvention = CallingConvention.Cdecl)]
            internal static extern int Finalize(IntPtr statement);

            [DllImport(Library, EntryPoint = "sqlite3_column_text", CallingConvention = CallingConvention.Cdecl)]
            internal static extern IntPtr ColumnText(IntPtr statement, int index);

            [DllImport(Library, EntryPoint = "sqlite3_column_bytes", CallingConvention = CallingConvention.Cdecl)]
            internal static extern int ColumnBytes(IntPtr statement, int index);

            [DllImport(Library, EntryPoint = "sqlite3_column_int", CallingConvention = CallingConvention.Cdecl)]
            internal static extern int ColumnInt(IntPtr statement, int index);

            [DllImport(Library, EntryPoint = "sqlite3_changes", CallingConvention = CallingConvention.Cdecl)]
            internal static extern int Changes(IntPtr database);

            [DllImport(Library, EntryPoint = "sqlite3_errmsg", CallingConvention = CallingConvention.Cdecl)]
            internal static extern IntPtr ErrorMessage(IntPtr database);
        }
    }
}
