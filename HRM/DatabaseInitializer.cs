using System;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HRM
{
    internal static class DatabaseInitializer
    {
        /// <summary>
        /// Checks whether the HRM database exists. If not, locates the SQL
        /// initialisation script next to the solution file (or the executable)
        /// and runs it automatically.
        /// </summary>
        public static void EnsureDatabaseExists()
        {
            string dbName = GetDatabaseName();

            if (DatabaseExists(dbName))
                return; // Nothing to do

            string scriptPath = FindScriptPath();

            if (scriptPath == null)
            {
                MessageBox.Show(
                    "The HRM database does not exist and the initialisation " +
                    "script \"Database_Migration.sql\" could not be found.\n\n" +
                    "Please place the script next to the application executable " +
                    "and restart.",
                    "HRM — Database Not Found",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            try
            {
                RunScript(scriptPath);
                MessageBox.Show(
                    "The HRM database was created successfully.",
                    "HRM — Database Initialised",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to initialise the HRM database:\n\n{ex.Message}",
                    "HRM — Initialisation Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                throw; // Re-throw so Program.Main can decide whether to abort
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────

        /// <summary>Extracts the database name from the app connection string.</summary>
        private static string GetDatabaseName()
        {
            string connStr = ConfigurationManager
                .ConnectionStrings["DefaultConnection"].ConnectionString;

            var builder = new SqlConnectionStringBuilder(connStr);
            return builder.InitialCatalog; // e.g. "HRM"
        }

        /// <summary>Returns true if the named database already exists on the server.</summary>
        private static bool DatabaseExists(string dbName)
        {
            // Connect to master to check existence
            string connStr = ConfigurationManager
                .ConnectionStrings["DefaultConnection"].ConnectionString;

            var builder = new SqlConnectionStringBuilder(connStr)
            {
                InitialCatalog = "master"
            };

            using (var conn = new SqlConnection(builder.ConnectionString))
            {
                conn.Open();
                using (var cmd = new SqlCommand(
                    "SELECT COUNT(*) FROM sys.databases WHERE name = @name", conn))
                {
                    cmd.Parameters.AddWithValue("@name", dbName);
                    return (int)cmd.ExecuteScalar() > 0;
                }
            }
        }

        /// <summary>
        /// Looks for "Database_Migration.sql" next to the running executable.
        /// This works both during development (bin\Debug / bin\Release) and
        /// after a ClickOnce / folder publish, because the .sql file is marked
        /// as Content with CopyToOutputDirectory in the project file.
        /// </summary>
        private static string FindScriptPath()
        {
            const string scriptName = "Database_Migration.sql";

            string exeDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)
                            ?? AppDomain.CurrentDomain.BaseDirectory;

            string candidate = Path.Combine(exeDir, scriptName);
            return File.Exists(candidate) ? candidate : null;
        }

        /// <summary>
        /// Reads a T-SQL script, splits it on GO batch terminators, and executes
        /// each batch against the server using a two-phase strategy:
        /// <list type="bullet">
        ///   <item>Phase 1 — batches containing CREATE/ALTER/DROP DATABASE are run
        ///     WITHOUT an explicit transaction.  SQL Server prohibits these statements
        ///     inside a transaction and throws "CREATE DATABASE statement not allowed
        ///     within multi-statement transaction" if you try.</item>
        ///   <item>Phase 2 — all remaining DDL batches (CREATE TABLE, constraints,
        ///     indexes, etc.) are run INSIDE a single transaction so that a mid-way
        ///     failure rolls back the entire schema cleanly.</item>
        /// </list>
        /// </summary>
        private static void RunScript(string scriptPath)
        {
            // Explicitly read as UTF-8 so that Bosnian/Croatian special characters
            // (ć, š, č, ž, đ) in column defaults and sample data are preserved.
            string script = File.ReadAllText(scriptPath, Encoding.UTF8);

            // Split on GO lines (case-insensitive, optional whitespace).
            string[] batches = Regex.Split(
                script,
                @"^\s*GO\s*$",
                RegexOptions.Multiline | RegexOptions.IgnoreCase);

            string connStr = ConfigurationManager
                .ConnectionStrings["DefaultConnection"].ConnectionString;

            // Use master as the starting point — the script switches databases itself
            var builder = new SqlConnectionStringBuilder(connStr)
            {
                InitialCatalog = "master"
            };

            using (var conn = new SqlConnection(builder.ConnectionString))
            {
                conn.Open();

                // ── Phase 1: non-transactional batches ─────────────────────────
                // CREATE / ALTER / DROP DATABASE cannot run inside a transaction.
                // Execute those batches first, each with an implicit auto-commit.
                foreach (string batch in batches)
                {
                    string trimmed = batch.Trim();
                    if (string.IsNullOrWhiteSpace(trimmed)) continue;
                    if (!IsNonTransactionalBatch(trimmed))  continue;

                    using (var cmd = new SqlCommand(trimmed, conn))
                    {
                        cmd.CommandTimeout = 300;
                        cmd.ExecuteNonQuery();
                    }
                }

                // ── Phase 2: transactional batches ─────────────────────────────
                // All remaining DDL (CREATE TABLE, FK constraints, indexes…) runs
                // inside a single transaction so a failure rolls everything back.
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (string batch in batches)
                        {
                            string trimmed = batch.Trim();
                            if (string.IsNullOrWhiteSpace(trimmed)) continue;
                            if (IsNonTransactionalBatch(trimmed))   continue; // already ran

                            using (var cmd = new SqlCommand(trimmed, conn, tx))
                            {
                                // Generous timeout — first-run schema creation can be slow
                                // on underpowered machines or over a network connection.
                                cmd.CommandTimeout = 300;
                                cmd.ExecuteNonQuery();
                            }
                        }

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Returns <c>true</c> when a batch contains a statement that SQL Server
        /// forbids inside an explicit transaction (CREATE / ALTER / DROP DATABASE).
        /// </summary>
        private static bool IsNonTransactionalBatch(string batch)
        {
            return Regex.IsMatch(
                batch,
                @"\b(CREATE|ALTER|DROP)\s+DATABASE\b",
                RegexOptions.IgnoreCase);
        }
    }
}
