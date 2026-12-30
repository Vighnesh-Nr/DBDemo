using System;
using System.Configuration;
using System.Data;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using Oracle.ManagedDataAccess.Client;
using System.IO;
using System.Text;
using Models;

namespace ClaimsLive.Controllers
{
    public class BrahmastraController : Controller
    {
        private const string TransactionKey = "BrahmastraTransactionManager";
        private const string BrahmastraStartedKey = "Brahmastra_Started";
        private const string CompletedStepsKey = "Brahmastra_CompletedSteps";
        private const string BackupDateKey = "Brahmastra_BackupDate";
        private const string CsBackupTableKey = "Brahmastra_CsBackupTable";
        private const string GsBackupTableKey = "Brahmastra_GsBackupTable";
        private const string DaBackupTableKey = "Brahmastra_DaBackupTable";
        private static readonly object BrahmastraFileLogLock = new object();
        private string ConnectionString
        {
            get
            {
                var setting = ConfigurationManager.ConnectionStrings["OracleCnnString"];
                if (setting == null || string.IsNullOrWhiteSpace(setting.ConnectionString))
                    throw new ConfigurationErrorsException(
                        "Connection string 'OracleCnnString' was not found in Web.config.");
                return setting.ConnectionString;
            }
        }

        private const string BrahmastraLogFilePathKey =
        "Brahmastra_LogFilePath";

   



        public class OracleTransactionManager
        {
            private OracleConnection _connection;
            private OracleTransaction _transaction;
            private string _connectionString;
        
            public OracleTransactionManager(string connectionString)
            {
                _connectionString = connectionString;
            }

            public void StartTransaction()
            {
                if (_connection == null)
                {
                    _connection = new OracleConnection(_connectionString);
                    _connection.Open();
                }

                if (_transaction == null)
                {
                    _transaction = _connection.BeginTransaction();
                }
            }

            public OracleConnection Connection => _connection;

            public OracleTransaction Transaction => _transaction;

            public void CommitTransaction()
            {
                if (_transaction != null)
                {
                    _transaction.Commit();
                    _transaction.Dispose();
                    _transaction = null;
                }
            }

            public void RollbackTransaction()
            {
                if (_transaction != null)
                {
                    _transaction.Rollback();
                    _transaction.Dispose();
                    _transaction = null;
                }
            }

            public void Dispose()
            {
                if (_transaction != null)
                {
                    _transaction.Dispose();
                }
                if (_connection != null)
                {
                    _connection.Close();
                    _connection.Dispose();
                    _connection = null;
                }
            }

        }




        [HttpGet]
        public ActionResult Brahmastra()
        {
            Session.Remove(TransactionKey);
            Session.Remove(BrahmastraStartedKey);
            Session.Remove(CompletedStepsKey);
            Session.Remove(BackupDateKey);
            Session.Remove(CsBackupTableKey);
            Session.Remove(GsBackupTableKey);
            Session.Remove(DaBackupTableKey);
            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult StartBrahmastra(
            string BackupDate,
            string CsBackupTable,
            string GsBackupTable,
            string DaBackupTable)
        {
            ResetBrahmastra();

            // 1. Validate Backup Date
            DateTime parsedBackupDate;

            if (string.IsNullOrWhiteSpace(BackupDate) ||
                !DateTime.TryParseExact(
                    BackupDate.Trim(),
                    "yyyy-MM-dd",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,
                    out parsedBackupDate))
            {
                return Json(new
                {
                    success = false,
                    field = "BackupDate",
                    message = "Please select a valid Backup Date."
                });
            }

            // 2. Validate required table names
            if (string.IsNullOrWhiteSpace(CsBackupTable))
            {
                return Json(new
                {
                    success = false,
                    field = "CsBackupTable",
                    message = "CS Backup Table is required."
                });
            }

            if (string.IsNullOrWhiteSpace(GsBackupTable))
            {
                return Json(new
                {
                    success = false,
                    field = "GsBackupTable",
                    message = "GS Backup Table is required."
                });
            }

            if (string.IsNullOrWhiteSpace(DaBackupTable))
            {
                return Json(new
                {
                    success = false,
                    field = "DaBackupTable",
                    message = "DA Backup Table is required."
                });
            }

            // 3. Validate basic table-name format
            string tableNamePattern = @"^[A-Za-z_][A-Za-z0-9_]{0,127}$";

            if (!System.Text.RegularExpressions.Regex.IsMatch(
                    CsBackupTable.Trim(), tableNamePattern))
            {
                return Json(new
                {
                    success = false,
                    field = "CsBackupTable",
                    message = "Invalid CS Backup Table name."
                });
            }

            if (!System.Text.RegularExpressions.Regex.IsMatch(
                    GsBackupTable.Trim(), tableNamePattern))
            {
                return Json(new
                {
                    success = false,
                    field = "GsBackupTable",
                    message = "Invalid GS Backup Table name."
                });
            }

            if (!System.Text.RegularExpressions.Regex.IsMatch(
                    DaBackupTable.Trim(), tableNamePattern))
            {
                return Json(new
                {
                    success = false,
                    field = "DaBackupTable",
                    message = "Invalid DA Backup Table name."
                });
            }

            // 4. Prevent duplicate table names
            if (string.Equals(
                    CsBackupTable.Trim(),
                    GsBackupTable.Trim(),
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(
                    CsBackupTable.Trim(),
                    DaBackupTable.Trim(),
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(
                    GsBackupTable.Trim(),
                    DaBackupTable.Trim(),
                    StringComparison.OrdinalIgnoreCase))
            {
                return Json(new
                {
                    success = false,
                    message = "CS, GS, and DA Backup Table names must be different."
                });
            }

            // 5. Normalize names and append timestamp
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");

            CsBackupTable =
                NormalizeBackupTableName(CsBackupTable) + "_" + timestamp;

            GsBackupTable =
                NormalizeBackupTableName(GsBackupTable) + "_" + timestamp;

            DaBackupTable =
                NormalizeBackupTableName(DaBackupTable) + "_" + timestamp;

            if (CsBackupTable == null ||
                GsBackupTable == null ||
                DaBackupTable == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Enter valid Oracle backup table names."
                });
            }

            if (CsBackupTable.Equals(
                    GsBackupTable, StringComparison.OrdinalIgnoreCase) ||
                CsBackupTable.Equals(
                    DaBackupTable, StringComparison.OrdinalIgnoreCase) ||
                GsBackupTable.Equals(
                    DaBackupTable, StringComparison.OrdinalIgnoreCase))
            {
                return Json(new
                {
                    success = false,
                    message = "CS, GS, and DA backup table names must be different."
                });
            }

            // 6. Initialize one log file for this workflow
            try
            {
                string logDirectory =
                    ConfigurationManager.AppSettings["SuccessLogDirectory"];

                if (string.IsNullOrWhiteSpace(logDirectory))
                {
                    return Json(new
                    {
                        success = false,
                        message = "SuccessLogDirectory is not configured in Web.config."
                    });
                }

                string dailyDirectory = Path.Combine(
                    logDirectory,
                    DateTime.Now.ToString("yyyy-MM-dd"));

                Directory.CreateDirectory(dailyDirectory);

                string logFileName =
                    "Brahmastra_Execution_Log_" +
                    DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") +
                    ".txt";

                string logFilePath = Path.Combine(
                    dailyDirectory,
                    logFileName);

                System.IO.File.WriteAllText(
                    logFilePath,
                    "BRAHMASTRA WORKFLOW LOG" +
                    Environment.NewLine +
                    "Started : " +
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") +
                    Environment.NewLine +
                    "Backup Date : " +
                    parsedBackupDate.ToString("yyyy-MM-dd") +
                    Environment.NewLine +
                    "CS Backup Table : " + CsBackupTable +
                    Environment.NewLine +
                    "GS Backup Table : " + GsBackupTable +
                    Environment.NewLine +
                    "DA Backup Table : " + DaBackupTable +
                    Environment.NewLine,
                    System.Text.Encoding.UTF8);

                // Keep this path until Commit/Rollback logging finishes.
                Session[BrahmastraLogFilePathKey] = logFilePath;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "Unable to initialize Brahmastra log file: " + ex);

                return Json(new
                {
                    success = false,
                    message = "Unable to create log file. Check folder permissions."
                });
            }

            // 7. Save workflow state in Session
            Session[BackupDateKey] =
                parsedBackupDate.ToString("yyyy-MM-dd");

            Session[CsBackupTableKey] = CsBackupTable;
            Session[GsBackupTableKey] = GsBackupTable;
            Session[DaBackupTableKey] = DaBackupTable;

            Session[BrahmastraStartedKey] = true;
            Session[CompletedStepsKey] = new HashSet<int>();

            // 8. Generate all 12 queries on the server
            var queries = new List<object>();

            for (int step = 1; step <= 12; step++)
            {
                queries.Add(new
                {
                    step = step,
                    query = GenerateStepQuery(step)
                });
            }

            return Json(new
            {
                success = true,
                message = "Brahmastra started. Backend queries loaded. Execute Step 1 first.",
                nextStep = 1,
                queries = queries
            });
        }

        private string NormalizeBackupTableName(string tableName)
        {
            if (string.IsNullOrWhiteSpace(tableName)) return null;
            tableName = tableName.Trim();
            if (!Regex.IsMatch(tableName, @"^[A-Za-z][A-Za-z0-9_$#]{0,29}$"))
                return null;
            return tableName.ToUpperInvariant();
        }

        private string GetBackupTableName(string sourceTable)
        {
            string key = sourceTable.Equals("CS", StringComparison.OrdinalIgnoreCase) ? CsBackupTableKey :
                         sourceTable.Equals("GS", StringComparison.OrdinalIgnoreCase) ? GsBackupTableKey :
                         DaBackupTableKey;
            string tableName = Session[key] as string;
            if (string.IsNullOrWhiteSpace(tableName) ||
                !Regex.IsMatch(tableName, @"^[A-Z][A-Z0-9_$#]{0,29}$"))
                throw new InvalidOperationException("Backup table configuration is missing or invalid.");
            return "AFZALDB." + tableName;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Execute(int step)
        {
            string query = null;

            if (step < 1 || step > 12)
                return Json(new { success = false, message = "Invalid step number." });

            bool started = Session[BrahmastraStartedKey] != null &&
                           Convert.ToBoolean(Session[BrahmastraStartedKey]);
            if (!started)
            {
                return Json(new
                {
                    success = false,
                    restartRequired = true,
                    step = step,
                    query = "",
                    message = "Brahmastra has not been started. Click Start Brahmastra first.",
                    error = "Workflow is not started."
                });
            }

            var completedSteps = Session[CompletedStepsKey] as HashSet<int>;
            if (completedSteps == null)
            {
                ResetBrahmastra();
                return Json(new
                {
                    success = false,
                    restartRequired = true,
                    step = step,
                    query = "",
                    message = "Brahmastra session expired. Restart from Step 1.",
                    error = "Workflow session expired."
                });
            }

            int expectedStep = completedSteps.Count + 1;
            if (step != expectedStep)
            {
                query = GenerateStepQuery(step);
                LogBrahmastraExecution(step, query, "ERROR",
                    "Invalid step order. Expected Step " + expectedStep + " but received Step " + step + ".");
                ResetBrahmastra();
                return Json(new
                {
                    success = false,
                    restartRequired = true,
                    step = step,
                    query = query,
                    message = "Step order is invalid. Workflow has been reset.",
                    error = "Step " + expectedStep + " must be completed first."
                });
            }

            try
            {
                query = GenerateStepQuery(step);
                if (string.IsNullOrWhiteSpace(query))
                    throw new InvalidOperationException("Configured SQL query is missing.");

                query = query.Trim().TrimEnd(';').Trim();
                if (query.IndexOf(';') >= 0)
                    throw new InvalidOperationException("Only one SQL statement is allowed per step.");

                ActionResult result;
                switch (step)
                {
                    case 1:
                        if (!Regex.IsMatch(query, @"^ALTER\s+TRIGGER\s+DD\s+DISABLE$", RegexOptions.IgnoreCase))
                            result = InvalidQuery(step, query);
                        else
                        {
                            query = GenerateStepQuery(step);
                            ExecuteNonQuery(query);
                            result = Success("Step 1 completed successfully. Trigger disabled.");
                        }
                        break;
                    case 2: result = ExecuteBackup(query, "CS", 2); break;
                    case 3: result = ValidateBackupCount(query, "CS", 3); break;
                    case 4: result = ExecuteBackup(query, "GS", 4); break;
                    case 5: result = ValidateBackupCount(query, "GS", 5); break;
                    case 6: result = ExecuteBackup(query, "DA", 6); break;
                    case 7: result = ValidateBackupCount(query, "DA", 7); break;
                    case 8:
                        result = StartsWithTarget(query, "UPDATE", "AFZALDB.CS")
                            ? ExecuteDml(query) : InvalidQuery(step, query);
                        break;
                    case 9:
                        result = StartsWithTarget(query, "UPDATE", "AFZALDB.GS")
                            ? ExecuteDml(query) : InvalidQuery(step, query);
                        break;
                    case 10:
                        result = Regex.IsMatch(query, @"^DELETE\s+FROM\s+AFZALDB\.BRAHMASTRA_TEST$", RegexOptions.IgnoreCase)
                            ? ExecuteDml(query) : InvalidQuery(step, query);
                        break;
                    case 11:
                        result = Regex.IsMatch(query, @"^INSERT\s+INTO\s+AFZALDB\.BRAHMASTRA_TEST\s+SELECT\b", RegexOptions.IgnoreCase)
                            || Regex.IsMatch(query, @"^INSERT\s+INTO\s+AFZALDB\.BRAHMASTRA_TEST\s+VALUES\s*\(", RegexOptions.IgnoreCase)
                            ? ExecuteDml(query) : InvalidQuery(step, query);
                        break;
                    case 12:
                        result = Regex.IsMatch(query, @"^INSERT\s+INTO\s+AFZALDB\.DA\s+SELECT\b", RegexOptions.IgnoreCase)
                            ? ExecuteDml(query) : InvalidQuery(step, query);
                        break;
                    default: result = InvalidQuery(step, query); break;
                }

                bool success = GetJsonSuccess(result);
                if (!success)
                {
                    string failureMessage = "Step " + step + " validation or execution failed.";
                    LogBrahmastraExecution(step, query, "ERROR", failureMessage);
                    ResetBrahmastra();
                    return Json(new
                    {
                        success = false,
                        restartRequired = true,
                        step = step,
                        query = query,
                        message = failureMessage,
                        error = GetJsonMessage(result) ?? "Query validation or backup count validation failed."
                    });
                }

                LogBrahmastraExecution(step, query, "SUCCESS", GetJsonMessage(result) ?? ("Step " + step + " completed successfully."));
                completedSteps.Add(step);
                Session[CompletedStepsKey] = completedSteps;

                // Return step information along with the original result.
                var data = GetJsonData(result);
                return Json(new
                {
                    success = true,
                    step = step,
                    query = query,
                    message = GetJsonMessage(result) ?? ("Step " + step + " completed successfully."),
                    transactionPending = GetJsonBool(data, "transactionPending"),
                    affectedRows = GetJsonLong(data, "affectedRows"),
                    originalCount = GetJsonLong(data, "originalCount"),
                    backupCount = GetJsonLong(data, "backupCount"),
                    nextStep = step < 12 ? step + 1 : (int?)null
                });
            }
            catch (Exception ex)
            {
                LogBrahmastraExecution(step, query, "ERROR", ex.ToString());
                ResetBrahmastra();
                return Json(new
                {
                    success = false,
                    restartRequired = true,
                    step = step,
                    query = query ?? "",
                    message = "Step " + step + " execution failed.",
                    error = ex.Message
                });
            }
        }

        private ActionResult ExecuteBackup(string query, string sourceTable, int step)
        {
            string expected = "CREATE TABLE " + GetBackupTableName(sourceTable) +
                              " AS SELECT * FROM AFZALDB." + sourceTable;
            if (!string.Equals(query, expected, StringComparison.OrdinalIgnoreCase))
                return InvalidQuery(step, query);

            // Oracle DDL implicitly commits. The backup table can remain if a later step fails.
            ExecuteNonQuery(query);
            return Success(sourceTable + " backup table created successfully. Oracle DDL auto-commits.");
        }

        private ActionResult ValidateBackupCount(string query, string sourceTable, int step)
        {
            string backupTable = GetBackupTableName(sourceTable);
            string expectedQuery = "SELECT COUNT(*) FROM " + backupTable;
            if (!string.Equals(query, expectedQuery, StringComparison.OrdinalIgnoreCase))
                return InvalidQuery(step, query);

            long originalCount;
            long backupCount;
            using (var connection = new OracleConnection(ConnectionString))
            {
                connection.Open();
                originalCount = GetCount(connection, "AFZALDB." + sourceTable);
                backupCount = GetCount(connection, backupTable);
            }

            bool matched = originalCount == backupCount;
            return Json(new
            {
                success = matched,
                message = matched
                    ? sourceTable + " original and backup counts matched."
                    : sourceTable + " backup count mismatch. Do not continue.",
                originalCount = originalCount,
                backupCount = backupCount,
                transactionPending = HasPendingTransaction()
            });
        }

        private long GetCount(OracleConnection connection, string tableName)
        {
            if (!Regex.IsMatch(tableName, @"^AFZALDB\.[A-Z][A-Z0-9_$#]*$", RegexOptions.IgnoreCase))
                throw new InvalidOperationException("Invalid table identifier.");
            using (var command = new OracleCommand("SELECT COUNT(*) FROM " + tableName, connection))
            {
                command.CommandTimeout = 0;
                return Convert.ToInt64(command.ExecuteScalar());
            }
        }

        private void ExecuteNonQuery(string query)
        {
            using (var connection = new OracleConnection(ConnectionString))
            using (var command = new OracleCommand(query, connection))
            {
                connection.Open();
                command.CommandTimeout = 0;
                command.ExecuteNonQuery();
            }
        }

        private ActionResult ExecuteDml(string query)
        {
            var manager = Session[TransactionKey]
                as BrahmastraOracleTransactionManager;

            try
            {
                if (manager == null)
                {
                    var connection = new OracleConnection(ConnectionString);
                    connection.Open();

                    try
                    {
                        manager = new BrahmastraOracleTransactionManager(
                            connection,
                            connection.BeginTransaction(IsolationLevel.ReadCommitted)
                        );

                        Session[TransactionKey] = manager;
                    }
                    catch
                    {
                        connection.Dispose();
                        throw;
                    }
                }

                int affectedRows = manager.ExecuteNonQuery(query);

                Session[TransactionKey] = manager;

                return Json(new
                {
                    success = true,
                    message = "Query executed. DML changes are pending; Commit or Rollback explicitly.",
                    affectedRows = affectedRows,
                    transactionPending = true
                });
            }
            catch (Exception ex)
            {
                // Error occurred: Rollback transaction
                try
                {
                    if (manager != null)
                    {
                        manager.Rollback();
                        manager.Dispose();
                    }
                }
                catch (Exception rollbackEx)
                {
                    Logger.LogError("RollbackError", rollbackEx);
                }
                finally
                {
                    Session[TransactionKey] = null;
                }

                Logger.LogError("ExecuteDmlError", ex);

                return Json(new
                {
                    success = false,
                    message = "Query execution failed. Transaction has been rolled back.",
                    error = ex.Message,
                    transactionPending = false
                });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Commit()
        {
            return CompleteTransaction(true);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Rollback()
        {
            return CompleteTransaction(false);
        }

        private ActionResult CompleteTransaction(bool commit)
        {
            var manager = Session[TransactionKey] as BrahmastraOracleTransactionManager;
            if (manager == null)
                return Json(new { success = false, message = "No transaction is pending.", transactionPending = false });

            try
            {
                if (commit) manager.Commit();
                else manager.Rollback();

                Session.Remove(TransactionKey);
                manager.Dispose();

                LogBrahmastraExecution(0, commit ? "COMMIT" : "ROLLBACK", "SUCCESS",
                    commit ? "Transaction committed successfully." : "Transaction rolled back successfully.");

                return Json(new
                {
                    success = true,
                    message = commit ? "Transaction committed successfully." : "Transaction rolled back successfully.",
                    transactionPending = false
                });
            }
            catch (Exception ex)
            {
                LogBrahmastraExecution(0, commit ? "COMMIT" : "ROLLBACK", "ERROR", ex.ToString());
                return Json(new
                {
                    success = false,
                    message = "Transaction operation failed.",
                    error = ex.Message,
                    transactionPending = true
                });
            }
        }

        private void ResetBrahmastra()
        {
            var manager = Session[TransactionKey] as BrahmastraOracleTransactionManager;
            if (manager != null)
            {
                try { manager.Rollback(); }
                catch { /* Best effort; DDL already committed by Oracle cannot be rolled back. */ }
                finally { manager.Dispose(); }
            }

            Session.Remove(TransactionKey);
            Session.Remove(BrahmastraStartedKey);
            Session.Remove(CompletedStepsKey);
            Session.Remove(BackupDateKey);
            Session.Remove(CsBackupTableKey);
            Session.Remove(GsBackupTableKey);
            Session.Remove(DaBackupTableKey);
        }

        private bool StartsWithTarget(string query, string keyword, string target)
        {
            return Regex.IsMatch(query,
                @"^" + Regex.Escape(keyword) + @"\s+" + Regex.Escape(target) + @"\b",
                RegexOptions.IgnoreCase);
        }

        private ActionResult InvalidQuery(int step, string query)
        {
            return Json(new
            {
                success = false,
                step = step,
                query = query,
                message = "SQL query is not valid for Step " + step + "."
            });
        }

        private ActionResult Success(string message)
        {
            return Json(new { success = true, message = message, transactionPending = HasPendingTransaction() });
        }

        private bool HasPendingTransaction()
        {
            return Session[TransactionKey] is BrahmastraOracleTransactionManager;
        }

        private string GenerateStepQuery(int step)
        {
            switch (step)
            {
                case 1: return "ALTER TRIGGER DD DISABLE";
                case 2: return GenerateBackupQuery("CS");
                case 3: return "SELECT COUNT(*) FROM " + GetBackupTableName("CS");
                case 4: return GenerateBackupQuery("GS");
                case 5: return "SELECT COUNT(*) FROM " + GetBackupTableName("GS");
                case 6: return GenerateBackupQuery("DA");
                case 7: return "SELECT COUNT(*) FROM " + GetBackupTableName("DA");
                case 8: return "UPDATE AFZALDB.CS SET DESCRIPTION = 'null'";
                case 9: return "UPDATE AFZALDB.GS SET DESCRIPTION = 'tttttt'";
                case 10: return "DELETE FROM AFZALDB.BRAHMASTRA_TEST";
                case 11: return "INSERT INTO AFZALDB.BRAHMASTRA_TEST VALUES (10, 'Test Record 1')";
                case 12: return "INSERT INTO AFZALDB.DA SELECT * FROM AFZALDB.DAD";
                default: throw new ArgumentOutOfRangeException("step");
            }
        }

        private string GenerateBackupQuery(string sourceTable)
        {
            return "CREATE TABLE " + GetBackupTableName(sourceTable) +
                   " AS SELECT * FROM AFZALDB." + sourceTable;
        }


        private void LogBrahmastraExecution(
            int step,
            string query,
            string status,
            string message)
        {
            string schemaName = "afzal";
            string tableName = "agg";

            // 1. File logging: All steps in the same workflow file
            try
            {
                string filePath =
                    Session[BrahmastraLogFilePathKey] as string;

                if (string.IsNullOrWhiteSpace(filePath))
                {
                    throw new InvalidOperationException(
                        "Brahmastra workflow log file is not initialized. " +
                        "Initialize it in StartBrahmastra().");
                }

                string logStatus = (status ?? "ERROR")
                    .Trim()
                    .ToUpperInvariant();

                string logEntry =
                    Environment.NewLine +
                    "==================================================" +
                    Environment.NewLine +
                    "Timestamp : " +
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") +
                    Environment.NewLine +
                    "Status    : " + logStatus +
                    Environment.NewLine +
                    "Step      : " +
                    (step == 0 ? "COMMIT / ROLLBACK" : step.ToString()) +
                    Environment.NewLine +
                    "Schema    : " + schemaName +
                    Environment.NewLine +
                    "Table     : " + tableName +
                    Environment.NewLine +
                    "Query     : " + (query ?? string.Empty) +
                    Environment.NewLine +
                    "Message   : " + (message ?? string.Empty) +
                    Environment.NewLine;

                lock (BrahmastraFileLogLock)
                {
                    System.IO.File.AppendAllText(
                        filePath,
                        logEntry,
                        System.Text.Encoding.UTF8);
                }
            }
            catch (Exception fileLogException)
            {
                System.Diagnostics.Trace.TraceError(
                    "Brahmastra text file logging failed: " +
                    fileLogException);
            }

            // 2. Oracle database logging
            const string sql = @"
        INSERT INTO AFZALDB.BRAHMASTRA_EXECUTION_LOG
        (
            FILE_NAME,
            STEP_NO,
            QUERY_TEXT,
            SCHEMA_NAME,
            TABLE_NAME,
            STATUS,
            MESSAGE,
            CREATED_DATE
        )
        VALUES
        (
            :fileName,
            :stepNo,
            :queryText,
            :schemaName,
            :tableName,
            :status,
            :message,
            SYSTIMESTAMP
        )";

            try
            {
                using (var connection =
                    new OracleConnection(ConnectionString))
                using (var command =
                    new OracleCommand(sql, connection))
                {
                    connection.Open();
                    command.BindByName = true;

                    string fileName =
                        Session[BrahmastraLogFilePathKey] as string;

                    command.Parameters.Add(
                        "fileName", OracleDbType.Varchar2)
                        .Value = string.IsNullOrWhiteSpace(fileName)
                            ? "BrahmastraController.cs"
                            : Path.GetFileName(fileName);

                    command.Parameters.Add(
                        "stepNo", OracleDbType.Int32)
                        .Value = step;

                    command.Parameters.Add(
                        "queryText", OracleDbType.Clob)
                        .Value = query ?? string.Empty;

                    command.Parameters.Add(
                        "schemaName", OracleDbType.Varchar2)
                        .Value = schemaName;

                    command.Parameters.Add(
                        "tableName", OracleDbType.Varchar2)
                        .Value = tableName;

                    command.Parameters.Add(
                        "status", OracleDbType.Varchar2)
                        .Value = status ?? "ERROR";

                    command.Parameters.Add(
                        "message", OracleDbType.Clob)
                        .Value = message ?? string.Empty;

                    command.ExecuteNonQuery();
                }
            }
            catch (Exception logException)
            {
                System.Diagnostics.Trace.TraceError(
                    "Brahmastra database logging failed: " +
                    logException);
            }
        }





        private object GetJsonData(ActionResult result)
        {
            var json = result as JsonResult;
            return json == null ? null : json.Data;
        }

        private bool GetJsonSuccess(ActionResult result)
        {
            object data = GetJsonData(result);
            if (data == null) return false;
            var property = data.GetType().GetProperty("success");
            return property != null && property.GetValue(data, null) is bool &&
                   (bool)property.GetValue(data, null);
        }

        private string GetJsonMessage(ActionResult result)
        {
            object data = GetJsonData(result);
            if (data == null) return null;
            var property = data.GetType().GetProperty("message");
            return property == null ? null : Convert.ToString(property.GetValue(data, null));
        }

        private bool GetJsonBool(object data, string name)
        {
            if (data == null) return false;
            var property = data.GetType().GetProperty(name);
            return property != null && property.GetValue(data, null) is bool &&
                   (bool)property.GetValue(data, null);
        }

        private long? GetJsonLong(object data, string name)
        {
            if (data == null) return null;
            var property = data.GetType().GetProperty(name);
            if (property == null) return null;
            object value = property.GetValue(data, null);
            if (value == null) return null;
            try { return Convert.ToInt64(value); }
            catch { return null; }
        }
    }

    // This manager assumes InProc Session and one web worker.
    public sealed class BrahmastraOracleTransactionManager : IDisposable
    {
        private readonly OracleConnection _connection;
        private readonly OracleTransaction _transaction;
        private bool _completed;
        private bool _disposed;

        public BrahmastraOracleTransactionManager(OracleConnection connection, OracleTransaction transaction)
        {
            if (connection == null) throw new ArgumentNullException("connection");
            if (transaction == null) throw new ArgumentNullException("transaction");
            _connection = connection;
            _transaction = transaction;
        }

        public int ExecuteNonQuery(string query)
        {
            if (_completed || _disposed)
                throw new InvalidOperationException("Transaction is no longer active.");

            using (var command = new OracleCommand(query, _connection))
            {
                command.Transaction = _transaction;
                command.CommandTimeout = 0;
                return command.ExecuteNonQuery();
            }
        }

        public void Commit()
        {
            if (_completed || _disposed) throw new InvalidOperationException("Transaction is no longer active.");
            _transaction.Commit();
            _completed = true;
        }

        public void Rollback()
        {
            if (_completed || _disposed) throw new InvalidOperationException("Transaction is no longer active.");
            _transaction.Rollback();
            _completed = true;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _transaction.Dispose();
            _connection.Dispose();
        }
    }
}

