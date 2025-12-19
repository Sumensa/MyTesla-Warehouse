using System;

namespace CommunicationLibrary.Results
{
    /// <summary>
    /// 读取结果
    /// </summary>
    public class ReadResult
    {
        /// <summary>
        /// 是否成功
        /// </summary>
        public bool IsSuccess { get; set; }
        
        /// <summary>
        /// 读取的数据值
        /// </summary>
        public object Value { get; set; }
        
        /// <summary>
        /// 错误消息
        /// </summary>
        public string ErrorMessage { get; set; } = string.Empty;
        
        /// <summary>
        /// 原始数据
        /// </summary>
        public byte[] RawData { get; set; }
        
        /// <summary>
        /// 读取时间戳
        /// </summary>
        public DateTime Timestamp { get; set; } = DateTime.Now;
        
        /// <summary>
        /// 创建成功结果
        /// </summary>
        /// <param name="value">数据值</param>
        /// <returns>成功结果</returns>
        public static ReadResult Success(object value)
        {
            return new ReadResult
            {
                IsSuccess = true,
                Value = value,
                Timestamp = DateTime.Now
            };
        }
        
        /// <summary>
        /// 创建失败结果
        /// </summary>
        /// <param name="errorMessage">错误消息</param>
        /// <returns>失败结果</returns>
        public static ReadResult Failure(string errorMessage)
        {
            return new ReadResult
            {
                IsSuccess = false,
                ErrorMessage = errorMessage,
                Timestamp = DateTime.Now
            };
        }
    }
}