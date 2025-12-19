using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Text;
using System.Threading;

namespace Maui_L_M_System.Services.Logging
{
    public class FileLogger : ILogger, IDisposable
    {
        private readonly string _categoryName;
        private readonly string _logPath;
        private readonly int _maxLogFiles;
        private readonly long _maxLogSizeBytes;
        private readonly object _lock = new object();
        private bool _disposed = false;
        
        public FileLogger(string categoryName, string logPath, int maxLogFiles, long maxLogSizeBytes)
        {
            _categoryName = categoryName ?? throw new ArgumentNullException(nameof(categoryName));
            _logPath = logPath ?? throw new ArgumentNullException(nameof(logPath));
            _maxLogFiles = maxLogFiles;
            _maxLogSizeBytes = maxLogSizeBytes;
        }
        
        public IDisposable BeginScope<TState>(TState state) => null;
        
        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;
        
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {
            if (!IsEnabled(logLevel) || _disposed)
                return;
                
            try
            {
                var message = formatter(state, exception);
                if (string.IsNullOrEmpty(message))
                    return;
                    
                var logEntry = FormatLogEntry(logLevel, eventId, message, exception);
                WriteToFile(logEntry);
            }
            catch
            {
                // 防止日志记录本身出错影响应用程序
            }
        }
        
        private string FormatLogEntry(LogLevel logLevel, EventId eventId, string message, Exception exception)
        {
            var sb = new StringBuilder();
            
            sb.Append($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] ");
            sb.Append($"[{logLevel}] ");
            sb.Append($"[{_categoryName}] ");
            
            if (eventId.Id != 0)
            {
                sb.Append($"[{eventId.Id}] ");
            }
            
            sb.AppendLine(message);
            
            if (exception != null)
            {
                sb.AppendLine($"Exception: {exception}");
            }
            
            return sb.ToString();
        }
        
        private void WriteToFile(string logEntry)
        {
            lock (_lock)
            {
                try
                {
                    // 使用当前程序运行目录下的AppData文件夹存放日志
                    var currentDirectory = AppContext.BaseDirectory;
                    var fullLogPath = Path.Combine(currentDirectory, "AppData", "Logs", _logPath);
                    var logFileName = $"app_{DateTime.Now:yyyyMMdd}.log";
                    var logFilePath = Path.Combine(fullLogPath, logFileName);
                    
                    // 检查文件大小，如果超过限制则轮转
                    if (File.Exists(logFilePath))
                    {
                        var fileInfo = new FileInfo(logFilePath);
                        if (fileInfo.Length > _maxLogSizeBytes)
                        {
                            RotateLogFiles(fullLogPath, logFileName);
                        }
                    }
                    
                    File.AppendAllText(logFilePath, logEntry, Encoding.UTF8);
                    
                    // 清理旧日志文件
                    CleanupOldLogFiles(fullLogPath);
                }
                catch
                {
                    // 防止日志写入失败影响应用程序
                }
            }
        }
        
        private void RotateLogFiles(string logDirectory, string currentLogFileName)
        {
            try
            {
                var baseName = Path.GetFileNameWithoutExtension(currentLogFileName);
                var extension = Path.GetExtension(currentLogFileName);
                var currentLogPath = Path.Combine(logDirectory, currentLogFileName);
                
                // 轮转现有文件
                for (int i = _maxLogFiles - 1; i > 0; i--)
                {
                    var oldFile = Path.Combine(logDirectory, $"{baseName}_{i}{extension}");
                    var newFile = Path.Combine(logDirectory, $"{baseName}_{i + 1}{extension}");
                    
                    if (File.Exists(oldFile))
                    {
                        if (File.Exists(newFile))
                            File.Delete(newFile);
                        File.Move(oldFile, newFile);
                    }
                }
                
                // 移动当前文件
                var rotatedFile = Path.Combine(logDirectory, $"{baseName}_1{extension}");
                if (File.Exists(rotatedFile))
                    File.Delete(rotatedFile);
                File.Move(currentLogPath, rotatedFile);
            }
            catch
            {
                // 轮转失败时忽略错误
            }
        }
        
        private void CleanupOldLogFiles(string logDirectory)
        {
            try
            {
                var logFiles = Directory.GetFiles(logDirectory, "*.log");
                var cutoffDate = DateTime.Now.AddDays(-30); // 保留30天的日志
                
                foreach (var file in logFiles)
                {
                    var fileInfo = new FileInfo(file);
                    if (fileInfo.CreationTime < cutoffDate)
                    {
                        File.Delete(file);
                    }
                }
            }
            catch
            {
                // 清理失败时忽略错误
            }
        }
        
        public void Dispose()
        {
            _disposed = true;
        }
    }
}