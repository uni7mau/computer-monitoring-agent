using NLog;
using NLog.Targets;
using System;
using System.IO;
using System.Linq;

// Ở đây sử dụng NLog package:
// Install-Package NLog, NLog.Config, NLog.Schema
// Đặt file NLog.config vào project - đã tự sinh khi cài package, có thêm cả NLog.xsd
// Ghi targets và rules cho file NLog

namespace BTLService
{
    internal class LogHelper
    {
        private static readonly Logger logger = LogManager.GetCurrentClassLogger();

        public static void ClearLogFileOnStart()
        {
            try
            {
                // Tìm target đầu tiên là FileTarget
                var fileTarget = LogManager.Configuration.AllTargets.OfType<FileTarget>().FirstOrDefault();
                if (fileTarget != null)
                {
                    // Render file name để lấy đường dẫn đầy đủ
                    var logEventInfo = new LogEventInfo { Level = LogLevel.Info };
                    string filePath = fileTarget.FileName.Render(logEventInfo);

                    if (File.Exists(filePath))
                    {
                        File.WriteAllText(filePath, string.Empty);
                    }
                }
            }
            catch (Exception ex)
            {
                // Nếu thất bại (ví dụ file bị khóa), ghi log lỗi
                WriteLogError(new Exception("Failed to clear log file on startup.", ex));
            }
        }

        public static void WriteLogInfo(string message)
        {
            logger.Info(message);
        }

        public static void WriteLogError(Exception Ex)
        {
            logger.Error(Ex, Ex.Message);
        }
    }
}
