using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Automation.Infrastructure
{
    /// <summary>
    /// P0-03 & P2-01: Safely upgrades a SQLite v1 database copy to v2 using winsqlite3.dll.
    /// Always creates a backup copy before applying upgrade-v2.sql.
    /// </summary>
    public sealed class SqliteSchemaMigrator
    {
        private const int SQLITE_OK = 0;
        private const int SQLITE_ROW = 100;

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int sqlite3_open_v2(byte[] filename, out IntPtr db, int flags, IntPtr vfs);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int sqlite3_close(IntPtr db);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int sqlite3_exec(IntPtr db, byte[] sql, IntPtr callback, IntPtr arg, out IntPtr errmsg);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern void sqlite3_free(IntPtr ptr);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int nByte, out IntPtr stmt, IntPtr tail);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int sqlite3_step(IntPtr stmt);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern IntPtr sqlite3_column_text(IntPtr stmt, int iCol);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int sqlite3_finalize(IntPtr stmt);

        public static string UpgradeV1ToV2(string databasePath, string upgradeScriptPath)
        {
            string dbFull = LocalFilePath.Validate(databasePath, true);
            string sqlFull = LocalFilePath.Validate(upgradeScriptPath, true);
            string backupPath = dbFull + ".v1.bak";
            File.Copy(dbFull, backupPath, true);

            IntPtr db;
            int rc = sqlite3_open_v2(Utf8Z(dbFull), out db, 2 /* READWRITE */, IntPtr.Zero);
            if (rc != SQLITE_OK)
                throw new IOException("Cannot open SQLite database for migration. Code: " + rc);

            try
            {
                string version = QueryScalar(db, "PRAGMA user_version;");
                if (version == "2") return backupPath;
                if (version != "1")
                    throw new InvalidOperationException("Expected user_version = 1 before upgrade, found: " + version);

                string script = File.ReadAllText(sqlFull, Encoding.UTF8);
                IntPtr errPtr;
                int execRc = sqlite3_exec(db, Utf8Z(script), IntPtr.Zero, IntPtr.Zero, out errPtr);
                if (execRc != SQLITE_OK)
                {
                    string err = errPtr != IntPtr.Zero ? ReadUtf8(errPtr) : ("SQLite error " + execRc);
                    if (errPtr != IntPtr.Zero) sqlite3_free(errPtr);
                    throw new InvalidOperationException("Migration upgrade-v2.sql failed: " + err);
                }

                string newVersion = QueryScalar(db, "PRAGMA user_version;");
                if (newVersion != "2")
                    throw new InvalidOperationException("Expected user_version = 2 after upgrade, found: " + newVersion);

                return backupPath;
            }
            finally
            {
                sqlite3_close(db);
            }
        }

        public static string GetUserVersion(string databasePath)
        {
            string dbFull = LocalFilePath.Validate(databasePath, true);
            IntPtr db;
            int rc = sqlite3_open_v2(Utf8Z(dbFull), out db, 1 /* READONLY */, IntPtr.Zero);
            if (rc != SQLITE_OK) throw new IOException("Cannot open SQLite database.");
            try { return QueryScalar(db, "PRAGMA user_version;"); }
            finally { sqlite3_close(db); }
        }

        private static string QueryScalar(IntPtr db, string sql)
        {
            IntPtr stmt;
            int rc = sqlite3_prepare_v2(db, Utf8Z(sql), -1, out stmt, IntPtr.Zero);
            if (rc != SQLITE_OK) throw new InvalidOperationException("Prepare failed: " + rc);
            try
            {
                if (sqlite3_step(stmt) == SQLITE_ROW)
                    return ReadUtf8(sqlite3_column_text(stmt, 0));
                return null;
            }
            finally
            {
                sqlite3_finalize(stmt);
            }
        }

        private static byte[] Utf8Z(string text)
        {
            byte[] raw = Encoding.UTF8.GetBytes(text ?? "");
            byte[] z = new byte[raw.Length + 1];
            Buffer.BlockCopy(raw, 0, z, 0, raw.Length);
            return z;
        }

        private static string ReadUtf8(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero) return null;
            int len = 0;
            while (Marshal.ReadByte(ptr, len) != 0) len++;
            byte[] buf = new byte[len];
            Marshal.Copy(ptr, buf, 0, len);
            return Encoding.UTF8.GetString(buf);
        }
    }
}
