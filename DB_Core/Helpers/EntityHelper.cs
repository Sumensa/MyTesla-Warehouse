using DB_Core.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace DB_Core.Helpers
{
    /// <summary>
    /// 实体帮助类，用于获取实体的元数据信息
    /// </summary>
    public static class EntityHelper
    {
        /// <summary>
        /// 获取实体的表名
        /// </summary>
        public static string GetTableName<TEntity>()
        {
            var type = typeof(TEntity);
            var tableAttribute = type.GetCustomAttribute<TableAttribute>();
            return tableAttribute?.Name ?? type.Name;
        }
        
        /// <summary>
        /// 获取实体的主键属性
        /// </summary>
        public static PropertyInfo GetKeyProperty<TEntity>()
        {
            var type = typeof(TEntity);
            return type.GetProperties()
                .FirstOrDefault(p => p.GetCustomAttribute<KeyAttribute>() != null);
        }
        
        /// <summary>
        /// 获取实体的所有属性（排除忽略的属性）
        /// </summary>
        public static IEnumerable<PropertyInfo> GetProperties<TEntity>()
        {
            var type = typeof(TEntity);
            return type.GetProperties()
                .Where(p => p.GetCustomAttribute<ColumnAttribute>()?.Ignore != true);
        }
        
        /// <summary>
        /// 获取属性的列名
        /// </summary>
        public static string GetColumnName(PropertyInfo property)
        {
            if (property == null)
                throw new ArgumentNullException(nameof(property), "PropertyInfo 不能为 null");

            var columnAttribute = property.GetCustomAttribute<ColumnAttribute>();
            return columnAttribute?.Name ?? property.Name;
        }
        
        /// <summary>
        /// 获取实体的所有列名
        /// </summary>
        public static IEnumerable<string> GetColumnNames<TEntity>()
        {
            return GetProperties<TEntity>().Select(GetColumnName);
        }
        
        /// <summary>
        /// 获取实体的参数名（用于SQL参数）
        /// </summary>
        public static IEnumerable<string> GetParameterNames<TEntity>()
        {
            return GetProperties<TEntity>().Select(p => $"@{p.Name}");
        }
    }
} 