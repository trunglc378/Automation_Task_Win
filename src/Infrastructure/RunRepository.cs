using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application.Ports;
using Automation.Domain;

namespace Automation.Infrastructure
{
    public sealed class RunRepository : IRunRepository
    {
        private static readonly object InitializationLock = new object();
        private readonly string databasePath;

        public RunRepository(string databasePath, string schemaPath)
        {
            if (String.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("A database path is required.", "databasePath");
            if (String.IsNullOrWhiteSpace(schemaPath))
                throw new ArgumentException("A schema path is required.", "schemaPath");
            this.databasePath = Path.GetFullPath(databasePath);
            Directory.CreateDirectory(Path.GetDirectoryName(this.databasePath));

            lock (InitializationLock)
            {
                using (Database db = OpenDatabase())
                {
                    string version = db.SchemaVersion();
                    if (version == "0")
                    {
                        db.ExecuteScript(File.ReadAllText(schemaPath, Encoding.UTF8));
                        version = db.SchemaVersion();
                    }
                    if (version != "1" && version != "2")
                        throw new InvalidOperationException("Unsupported SQLite schema version.");
                }
            }
        }

        public Task InitializeRunAsync(RunSpec spec, RunSnapshot snapshot, CancellationToken ct)
        {
            if (spec == null || snapshot == null || spec.Records == null ||
                String.IsNullOrWhiteSpace(spec.RunId) || spec.RunId != snapshot.RunId ||
                String.IsNullOrWhiteSpace(spec.PathRef) || String.IsNullOrWhiteSpace(spec.VersionHash))
                throw new ArgumentException("The run, workflow version and record identities are required.");

            return Task.Run(delegate
            {
                using (Database db = OpenDatabase())
                {
                    db.Begin();
                    string workflowId = null;
                    db.Query("SELECT id FROM workflow WHERE definition_path = ? AND version_hash = ?",
                        delegate(IntPtr row) { workflowId = Database.Column(row, 0); }, spec.PathRef, spec.VersionHash);
                    if (workflowId == null)
                    {
                        workflowId = Guid.NewGuid().ToString("N");
                        db.Execute("INSERT INTO workflow(id, name, definition_path, version_hash) VALUES (?,?,?,?)",
                            workflowId, Path.GetFileName(spec.PathRef), spec.PathRef, spec.VersionHash);
                    }

                    string now = UtcNow();
                    db.Execute("INSERT INTO run(id, workflow_id, version_hash, state, started_at, ended_at) VALUES (?,?,?,?,?,?)",
                        spec.RunId, workflowId, spec.VersionHash, StateCode(snapshot.State), now,
                        IsTerminal(snapshot.State) ? now : null);
                    foreach (RecordInput item in spec.Records)
                    {
                        ct.ThrowIfCancellationRequested();
                        db.Execute("INSERT INTO record(id, run_id, item_key, state, step_key, updated_at) VALUES (?,?,?,'PENDING','',?)",
                            item.RecordId, spec.RunId, item.RecordKey, now);
                    }

                    AddSnapshotEvent(db, snapshot, now);
                    ct.ThrowIfCancellationRequested();
                    db.Commit();
                }
            }, ct);
        }

        public Task SaveRunAsync(RunSnapshot snapshot, CancellationToken ct)
        {
            if (snapshot == null)
                throw new ArgumentNullException("snapshot");

            return Task.Run(delegate
            {
                using (Database db = OpenDatabase())
                {
                    db.Begin();
                    string now = UtcNow();
                    string state = StateCode(snapshot.State);
                    int changed = db.Execute(
                        "UPDATE run SET state = ?, ended_at = COALESCE(ended_at, ?) WHERE id = ? " +
                        "AND (ended_at IS NULL OR state = ?)",
                        state, IsTerminal(snapshot.State) ? now : null, snapshot.RunId, state);
                    if (changed != 1)
                        throw new InvalidOperationException("Run does not exist or has already ended.");

                    AddSnapshotEvent(db, snapshot, now);
                    ct.ThrowIfCancellationRequested();
                    db.Commit();
                }
            }, ct);
        }

        public Task<bool> MarkInFlightAsync(string runId, string recordId, string stepKey,
            RecordState expectedState, CancellationToken ct)
        {
            if (expectedState != RecordState.Pending)
                return Task.FromResult(false);
            return UpdateRecordAsync(runId, recordId, stepKey, expectedState,
                RecordState.InFlight, null, "RECORD_IN_FLIGHT", ct);
        }

        public Task<bool> RecordOutcomeAsync(StepContext context, StepOutcome outcome, RecordState expectedState,
            CancellationToken ct)
        {
            if (context == null)
                throw new ArgumentNullException("context");
            if (outcome == null)
                throw new ArgumentNullException("outcome");

            if (!context.FinalStep && (expectedState == RecordState.InFlight || expectedState == RecordState.Unknown))
                return Task.FromResult(false);

            RecordState nextState;
            string kind;
            string proof = null;
            switch (outcome.Kind)
            {
                case OutcomeKind.Confirmed:
                    nextState = context.FinalStep ? RecordState.Confirmed : RecordState.Pending;
                    proof = outcome.Evidence == null ? null : outcome.Evidence.Reference;
                    if (context.FinalStep && String.IsNullOrWhiteSpace(proof))
                        throw new ArgumentException("Confirmation requires evidence.", "outcome");
                    kind = "STEP_CONFIRMED";
                    break;
                case OutcomeKind.NotDispatched:
                    nextState = RecordState.Pending;
                    kind = "STEP_NOT_DISPATCHED";
                    break;
                case OutcomeKind.Failed:
                    nextState = RecordState.Failed;
                    kind = "STEP_FAILED";
                    break;
                case OutcomeKind.Unknown:
                    nextState = RecordState.Unknown;
                    kind = "STEP_UNKNOWN";
                    break;
                default:
                    throw new ArgumentOutOfRangeException("outcome");
            }

            return UpdateRecordAsync(context.RunId, context.RecordId, context.StepKey, expectedState,
                nextState, proof, kind, ct, context.Online);
        }

        public Task<RunSnapshot> LoadRecoveryAsync(string runId, CancellationToken ct)
        {
            return Task.Run(delegate
            {
                using (Database db = OpenDatabase())
                {
                    db.ExecuteScript("BEGIN");
                    RunSnapshot snapshot = null;
                    db.Query("SELECT state FROM run WHERE id = ?", delegate(IntPtr row)
                    {
                        snapshot = new RunSnapshot
                        {
                            RunId = runId,
                            State = (RunState)Enum.Parse(typeof(RunState), Database.Column(row, 0), true)
                        };
                    }, runId);
                    if (snapshot == null)
                        return null;

                    db.Query("SELECT kind, online FROM event WHERE run_id = ? AND kind GLOB 'RUN_SNAPSHOT:*' " +
                        "ORDER BY rowid DESC LIMIT 1", delegate(IntPtr row)
                    {
                        string[] cursor = Database.Column(row, 0).Split(':');
                        snapshot.Sequence = Int64.Parse(cursor[1], CultureInfo.InvariantCulture);
                        snapshot.RecordIndex = Int32.Parse(cursor[2], CultureInfo.InvariantCulture);
                        snapshot.StepIndex = Int32.Parse(cursor[3], CultureInfo.InvariantCulture);
                        snapshot.Online = Database.Column(row, 1) == "1";
                    }, runId);

                    db.Query("SELECT state, COUNT(*) FROM record WHERE run_id = ? GROUP BY state", delegate(IntPtr row)
                    {
                        string state = Database.Column(row, 0);
                        int count = Int32.Parse(Database.Column(row, 1), CultureInfo.InvariantCulture);
                        if (state == "CONFIRMED")
                            snapshot.Confirmed = count;
                        if (state == "FAILED")
                            snapshot.Failed = count;
                        if (state == "UNKNOWN" || state == "IN_FLIGHT")
                            snapshot.Unknown += count;
                    }, runId);
                    if (snapshot.Unknown > 0 && !IsTerminal(snapshot.State))
                        snapshot.State = RunState.Review;
                    ct.ThrowIfCancellationRequested();
                    db.Commit();
                    return snapshot;
                }
            }, ct);
        }

        private Task<bool> UpdateRecordAsync(string runId, string recordId, string stepKey,
            RecordState expectedState, RecordState nextState, string proof, string kind, CancellationToken ct,
            bool? onlineAtOutcome = null)
        {
            return Task.Run(delegate
            {
                using (Database db = OpenDatabase())
                {
                    db.Begin();
                    string now = UtcNow();
                    string expected = StateCode(expectedState);
                    int changed = db.Execute(
                        "UPDATE record SET state = ?, step_key = ?, proof = COALESCE(?, proof), updated_at = ? " +
                        "WHERE run_id = ? AND id = ? AND state = ? AND (? NOT IN ('IN_FLIGHT','UNKNOWN') OR step_key = ?)",
                        StateCode(nextState), stepKey, proof, now, runId, recordId, expected, expected, stepKey);
                    if (changed != 1)
                        return false;

                    string online = onlineAtOutcome == true ? "1" : "0";
                    if (!onlineAtOutcome.HasValue)
                        db.Query("SELECT online FROM event WHERE run_id = ? AND kind GLOB 'RUN_SNAPSHOT:*' ORDER BY rowid DESC LIMIT 1",
                            delegate(IntPtr row) { online = Database.Column(row, 0); }, runId);
                    AddEvent(db, runId, recordId, stepKey, kind, online, now);
                    ct.ThrowIfCancellationRequested();
                    db.Commit();
                    return true;
                }
            }, ct);
        }

        private static void AddSnapshotEvent(Database db, RunSnapshot snapshot, string now)
        {
            string kind = String.Format(CultureInfo.InvariantCulture, "RUN_SNAPSHOT:{0}:{1}:{2}",
                snapshot.Sequence, snapshot.RecordIndex, snapshot.StepIndex);
            AddEvent(db, snapshot.RunId, null, null, kind, snapshot.Online ? "1" : "0", now);
        }

        private static void AddEvent(Database db, string runId, string recordId, string stepKey,
            string kind, string online, string now)
        {
            db.Execute("INSERT INTO event(id, run_id, record_id, step_key, kind, online, at) VALUES (?,?,?,?,?,?,?)",
                Guid.NewGuid().ToString("N"), runId, recordId, stepKey, kind, online, now);
        }

        private static string StateCode(RecordState state)
        {
            return state == RecordState.InFlight ? "IN_FLIGHT" : state.ToString().ToUpperInvariant();
        }

        private static string StateCode(RunState state)
        {
            return state.ToString().ToUpperInvariant();
        }

        private static bool IsTerminal(RunState state)
        {
            return state == RunState.Completed || state == RunState.Failed ||
                state == RunState.Cancelled || state == RunState.Stopped;
        }


        private Database OpenDatabase()
        {
            return new Database(databasePath);
        }

        private static string UtcNow()
        {
            return DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
        }

        private sealed class Database : IDisposable
        {
            private const int Ok = 0;
            private const int Row = 100;
            private const int Done = 101;
            private static readonly IntPtr Transient = new IntPtr(-1);
            private IntPtr connection;

            public Database(string filename)
            {
                const int ReadWriteCreate = 0x00000002 | 0x00000004;
                int result = Native.Open(Utf8(filename), out connection, ReadWriteCreate, IntPtr.Zero);
                try
                {
                    Check(result);
                    Check(Native.BusyTimeout(connection, 5000));
                    ExecuteScript("PRAGMA foreign_keys = ON");
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            public string SchemaVersion()
            {
                string version = null;
                Query("PRAGMA user_version", delegate(IntPtr statement) { version = Column(statement, 0); });
                return version;
            }

            public void ExecuteScript(string sql)
            {
                Check(Native.Exec(connection, Utf8(sql), IntPtr.Zero, IntPtr.Zero, IntPtr.Zero));
            }

            public void Begin()
            {
                ExecuteScript("BEGIN IMMEDIATE");
            }

            public void Commit()
            {
                ExecuteScript("COMMIT");
            }

            public int Execute(string sql, params string[] values)
            {
                Query(sql, null, values);
                return Native.Changes(connection);
            }

            public void Query(string sql, Action<IntPtr> read, params string[] values)
            {
                IntPtr statement;
                Check(Native.Prepare(connection, Utf8(sql), -1, out statement, IntPtr.Zero));
                try
                {
                    for (int index = 0; index < values.Length; index++)
                    {
                        string value = values[index];
                        if (value == null)
                        {
                            Check(Native.BindNull(statement, index + 1));
                        }
                        else
                        {
                            byte[] bytes = Utf8(value);
                            Check(Native.BindText(statement, index + 1, bytes, bytes.Length - 1, Transient));
                        }
                    }

                    int result;
                    while ((result = Native.Step(statement)) == Row)
                    {
                        if (read != null)
                            read(statement);
                    }

                    if (result != Done)
                        Check(result);
                }
                finally
                {
                    Native.Finalize(statement);
                }
            }

            public static string Column(IntPtr statement, int index)
            {
                IntPtr address = Native.ColumnText(statement, index);
                return address == IntPtr.Zero ? null : ReadUtf8(address, Native.ColumnBytes(statement, index));
            }

            private void Check(int result)
            {
                if (result == Ok)
                    return;
                IntPtr address = connection == IntPtr.Zero ? IntPtr.Zero : Native.ErrorMessage(connection);
                int length = 0;
                if (address != IntPtr.Zero)
                {
                    while (Marshal.ReadByte(address, length) != 0)
                        length++;
                }

                throw new IOException("SQLite error " + result.ToString(CultureInfo.InvariantCulture) + ": " +
                    (address == IntPtr.Zero ? "No database connection." : ReadUtf8(address, length)));
            }

            private static string ReadUtf8(IntPtr address, int length)
            {
                byte[] bytes = new byte[length];
                Marshal.Copy(address, bytes, 0, length);
                return Encoding.UTF8.GetString(bytes);
            }

            private static byte[] Utf8(string text)
            {
                return Encoding.UTF8.GetBytes(text + "\0");
            }

            public void Dispose()
            {
                if (connection == IntPtr.Zero)
                    return;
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

            [DllImport(Library, EntryPoint = "sqlite3_changes", CallingConvention = CallingConvention.Cdecl)]
            internal static extern int Changes(IntPtr database);

            [DllImport(Library, EntryPoint = "sqlite3_errmsg", CallingConvention = CallingConvention.Cdecl)]
            internal static extern IntPtr ErrorMessage(IntPtr database);
        }
    }
}
