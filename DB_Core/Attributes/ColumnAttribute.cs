using System;

namespace DB_Core.Attributes
{
    /// <summary>
    /// 列特性，用于标记属性对应的数据库列名
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public class ColumnAttribute : Attribute
    {
        public string Name { get; }
        public bool Ignore { get; set; } = false;
        
        public ColumnAttribute(string name = null)
        {
            Name = name;
        }
    }
}