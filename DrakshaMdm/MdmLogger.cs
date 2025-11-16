using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Configuration;

namespace DrakshaMdm
{
    internal class MdmLogger
    {
        private static readonly string LogDirectory = ConfigurationManager.AppSettings["MdmLogDirectory"];
        private static readonly string LogFilePath = Path.Combine(LogDirectory, ConfigurationManager.AppSettings["LogFileName"]);
        private static readonly object LockObject = new object();
        private const long MaxLogSizeBytes = 1 * 1024 * 1024; // 1 MB


        static MdmLogger()
        {
            try
            {
                Directory.CreateDirectory(LogDirectory);
            }
            catch {
                string source = ConfigurationManager.AppSettings["EventLogName"];

                if (!EventLog.SourceExists(source))
                {
                    EventLog.CreateEventSource(source, "Application");
                }

                EventLog.WriteEntry(source,
                    $"Failed to create log directory '{LogDirectory}",
                    EventLogEntryType.Error);

                throw;
            }
        }

        public static void Info(string message)
           => WriteLog("INFO", message);

        public static void Warn(string message)
            => WriteLog("WARN", message);

        public static void Error(string message)
            => WriteLog("ERROR", message);

        private static void WriteLog(string level, string message)
        {
            string logLine = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}{Environment.NewLine}";

            try
            {
                lock (LockObject)
                {
                    RotateLogIfNeeded();
                    File.AppendAllText(LogFilePath, logLine);
                }
            }
            catch (Exception ex)
            {
                try
                {
                    if (!EventLog.SourceExists(ConfigurationManager.AppSettings["EventLogName"]))
                        EventLog.CreateEventSource(ConfigurationManager.AppSettings["EventLogName"], "Application");

                    EventLog.WriteEntry(ConfigurationManager.AppSettings["EventLogName"],
                        $"Failed to write to log file: {ex.Message}\nOriginal: {logLine}",
                        EventLogEntryType.Error);
                }
                catch { }
            }
        }

        private static void RotateLogIfNeeded()
        {
            try
            {
                FileInfo fi = new FileInfo(LogFilePath);
                if (!fi.Exists) return;

                if (fi.Length < MaxLogSizeBytes) return;

                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");

                string rotatedFile = Path.Combine(
                    LogDirectory,
                    $"{Path.GetFileNameWithoutExtension(LogFilePath)}_{timestamp}{Path.GetExtension(LogFilePath)}"
                );

                File.Move(LogFilePath, rotatedFile);
            }
            catch (Exception ex)
            {
                try
                {
                    string source = ConfigurationManager.AppSettings["EventLogName"];

                    if (!EventLog.SourceExists(source))
                        EventLog.CreateEventSource(source, "Application");

                    EventLog.WriteEntry(source,
                        $"Log rotation failed: {ex.Message}",
                        EventLogEntryType.Error);
                }
                catch { }
            }
        }


    }
}