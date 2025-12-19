using System.Threading.Tasks;

namespace DB_Core.Interfaces
{
    /// <summary>
    /// 表初始化器接口，用于自动建表
    /// </summary>
    public interface ITableInitializer
    {
        /// <summary>
        /// 确保表已创建
        /// </summary>
        /// <typeparam name="T">实体类型</typeparam>
        /// <returns>任务</returns>
        Task EnsureTableCreatedAsync<T>() where T : class;
    }
} 