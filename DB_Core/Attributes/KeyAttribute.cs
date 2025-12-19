using System;

namespace DB_Core.Attributes
{
    /// <summary>
    /// ID生成策略
    /// </summary>
    public enum IdGenerationStrategy
    {
        /// <summary>
        /// 数据库自动生成（AUTOINCREMENT）
        /// </summary>
        AutoIncrement,
        
        /// <summary>
        /// 手动设置（如GUID）
        /// </summary>
        Manual
    }

    /// <summary>
    /// 主键特性，用于标记主键属性
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public class KeyAttribute : Attribute
    {
        public bool IsIdentity { get; set; } = true;
        
        /// <summary>
        /// ID生成策略
        /// </summary>
        public IdGenerationStrategy GenerationStrategy { get; set; } = IdGenerationStrategy.AutoIncrement;
        
        public KeyAttribute(bool isIdentity = true, IdGenerationStrategy generationStrategy = IdGenerationStrategy.AutoIncrement)
        {
            IsIdentity = isIdentity;
            GenerationStrategy = generationStrategy;
        }
    }
}