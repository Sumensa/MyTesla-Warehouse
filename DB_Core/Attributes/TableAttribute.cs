using System;

namespace DB_Core.Attributes
{
    /// <summary>
    /// 表特性，用于标记实体类对应的数据库表名
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class TableAttribute : Attribute
    {
        public string Name { get; }
        
        public TableAttribute(string name)
        {
            Name = name;
        }
    }
}