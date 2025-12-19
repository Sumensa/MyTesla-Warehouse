using System;

namespace CommunicationLibrary.Results
{
    /// <summary>
    /// 写入结果
    /// </summary>
    public class WriteResult
    {
        /// <summary>
        /// 是否成功
        /// </summary>
        public bool IsSuccess { get; set; }
        
        /// <summary>
        /// 错误消息
        /// </summary>
        public string ErrorMessage { get; set; } = string.Empty;
        
        /// <summary>
        /// 写入时间戳
        /// </summary>
        public DateTime Timestamp { get; set; } = DateTime.Now;
        
        /// <summary>
        /// 创建成功结果
        /// </summary>
        /// <returns>成功结果</returns>
        public static WriteResult Success()
        {
            return new WriteResult
            {
                IsSuccess = true,
                Timestamp = DateTime.Now
            };
        }
        
        /// <summary>
        /// 创建失败结果
        /// </summary>
        /// <param name="errorMessage">错误消息</param>
        /// <returns>失败结果</returns>
        public static WriteResult Failure(string errorMessage)
        {
            return new WriteResult
            {
                IsSuccess = false,
                ErrorMessage = errorMessage,
                Timestamp = DateTime.Now
            };
        }
    }
}