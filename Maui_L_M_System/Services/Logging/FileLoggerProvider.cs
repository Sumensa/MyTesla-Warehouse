using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.IO;

namespace Maui_L_M_System.Services.Logging
{
    public class FileLoggerProvider : ILoggerProvider
    {
        private readonly IConfiguration _configuration;
        private readonly ConcurrentDictionary<string, FileLogger> _loggers = new();
        private readonly string _logPath;
        private readonly int _maxLogFiles;
        private readonly long _maxLogSizeBytes;
        
        public FileLoggerProvider(IConfiguration configuration)
        {
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            
            var loggingSection = _configuration.GetSection("Logging");
            _logPath = loggingSection["LogPath"] ?? "logs/";
            _maxLogFiles = int.TryParse(loggingSection["MaxLogFiles"], out var maxFiles) ? maxFiles : 10;
            _maxLogSizeBytes = long.TryParse(loggingSection["MaxLogSizeBytes"], out var maxSize) ? maxSize : 10485760; // 10MB
            
            // 使用当前程序运行目录下的AppData文件夹存放日志
            var currentDirectory = AppContext.BaseDirectory;
            var fullLogPath = Path.Combine(currentDirectory, "AppData", "Logs", _logPath);
            Directory.CreateDirectory(fullLogPath);
        }
        
        public ILogger CreateLogger(string categoryName)
        {
            return _loggers.GetOrAdd(categoryName, name => new FileLogger(name, _logPath, _maxLogFiles, _maxLogSizeBytes));
        }
        
        public void Dispose()
        {
            foreach (var logger in _loggers.Values)
            {
                logger.Dispose();
            }
            _loggers.Clear();
        }
    }
}