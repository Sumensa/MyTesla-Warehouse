namespace DB_Core.Models.DTOs
{
    /// <summary>
    /// 验证结果
    /// </summary>
    public class ValidationResult
    {
        /// <summary>
        /// 是否验证成功
        /// </summary>
        public bool IsValid { get; set; }
        
        /// <summary>
        /// 验证消息
        /// </summary>
        public string Message { get; set; } = string.Empty;
        
        /// <summary>
        /// 错误代码
        /// </summary>
        public string ErrorCode { get; set; }
        
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="isValid">是否验证成功</param>
        /// <param name="message">验证消息</param>
        /// <param name="errorCode">错误代码</param>
        public ValidationResult(bool isValid, string message, string errorCode = null)
        {
            IsValid = isValid;
            Message = message;
            ErrorCode = errorCode;
        }
        
        /// <summary>
        /// 创建成功的验证结果
        /// </summary>
        /// <param name="message">成功消息</param>
        /// <returns>验证结果</returns>
        public static ValidationResult Success(string message = "验证成功")
        {
            return new ValidationResult(true, message);
        }
        
        /// <summary>
        /// 创建失败的验证结果
        /// </summary>
        /// <param name="message">错误消息</param>
        /// <param name="errorCode">错误代码</param>
        /// <returns>验证结果</returns>
        public static ValidationResult Failure(string message, string errorCode = null)
        {
            return new ValidationResult(false, message, errorCode);
        }
    }
}