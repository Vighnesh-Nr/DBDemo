using System;
using System.Configuration;
using System.IO;
using System.Text;

namespace Models
{
    public static class Logger
    {
        private static readonly string LogDirectory;

        static Logger()
        {
            try
            {
                string configuredPath = ConfigurationManager.AppSettings["LogDirectory"];

                if (string.IsNullOrWhiteSpace(configuredPath))
                    throw new ConfigurationErrorsException("LogDirectory missing in config");

                LogDirectory = configuredPath;
            }
            catch
            {
                // last-resort fallback (still stable)
                LogDirectory = @"D:\LogFiles\ErrorLogFiles";
            }
        }


        // ------------------------------------------------------------
        // Basic Error Logger
        // ------------------------------------------------------------
        public static void LogError(string actionName, Exception ex)
        {
            WriteLog("QuerySchedulerConcrete", actionName, ex);
        }

        // ------------------------------------------------------------
        // Controller-based Error Logger
        // ------------------------------------------------------------
        public static void LogErrorForModel(string controllerName, string actionName, Exception ex)
        {
            WriteLog(controllerName, actionName, ex);
        }

        // ------------------------------------------------------------
        // Internal Shared Logger
        // ------------------------------------------------------------
        private static void WriteLog(string controllerName, string actionName, Exception ex)
        {
            try
            {
                // Ensure directory exists (safe: creates only if missing)
                if (!Directory.Exists(LogDirectory))
                {
                    Directory.CreateDirectory(LogDirectory);
                }
                // Create filename based on today's date → 1 दिन = 1 फ़ाइल
                string logFileName = "ErrorLog_" + DateTime.Now.ToString("yyyy-MM-dd") + ".txt";
                string logFilePath = Path.Combine(LogDirectory, logFileName);

                // Build the log message
                string logMessage = BuildErrorMessage(controllerName, actionName, ex);

                // Append to log file (day same → append, day change → new file automatically)
                File.AppendAllText(logFilePath, logMessage, Encoding.UTF8);
            }
            catch (Exception loggingEx)
            {
                System.Diagnostics.Debug.WriteLine("Logging failed: " + loggingEx.Message);
            }
        }
        // ------------------------------------------------------------
        // Build Error Message
        // ------------------------------------------------------------
        private static string BuildErrorMessage(string controllerName, string actionName, Exception ex)
        {
            StringBuilder sb = new StringBuilder();

            sb.AppendLine("------------------- Error Log Start -------------------");
            sb.AppendLine($"DateTime      : {DateTime.Now:yyyy-MM-dd hh:mm tt}");
            sb.AppendLine($"Controller    : {controllerName}");
            sb.AppendLine($"Action        : {actionName}");
            sb.AppendLine();

            AppendException(sb, ex, 1);

            sb.AppendLine("-------------------- Error Log End --------------------");
            sb.AppendLine();
            return sb.ToString();
        }

        // ------------------------------------------------------------
        // Recursive Exception Printer
        // ------------------------------------------------------------
        private static void AppendException(StringBuilder sb, Exception ex, int level)
        {
            if (ex == null) return;

            sb.AppendLine($"-- Exception Level {level} --");
            sb.AppendLine($"Message       : {ex.Message}");
            sb.AppendLine($"Source        : {ex.Source}");
            sb.AppendLine($"Target Site   : {ex.TargetSite}");
            sb.AppendLine("Stack Trace   :");
            sb.AppendLine(ex.StackTrace);
            sb.AppendLine();

            if (ex.InnerException != null)
            {
                sb.AppendLine("Inner Exception:");
                AppendException(sb, ex.InnerException, level + 1);
            }
        }
    }
}
