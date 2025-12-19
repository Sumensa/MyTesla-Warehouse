// Interfaces/IGenericRepository.cs
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace DB_Core.Interfaces
{
    /// <summary>
    /// 泛型仓储接口，支持任意类型的主键
    /// </summary>
    /// <typeparam name="TEntity">实体类型</typeparam>
    /// <typeparam name="TKey">主键类型</typeparam>
    public interface IGenericRepository<TEntity, TKey>
        where TEntity : class
    {
        // 基础CRUD操作
        Task<TEntity> GetByIdAsync(TKey id);
        Task<IEnumerable<TEntity>> GetAllAsync();
        Task<TKey> AddAsync(TEntity entity);
        Task<int> AddRangeAsync(IEnumerable<TEntity> entities);
        Task<bool> UpdateAsync(TEntity entity);
        Task<bool> DeleteAsync(TKey id);
        Task<bool> SoftDeleteAsync(TKey id);
        
        // 查询操作
        Task<IEnumerable<TEntity>> GetPagedAsync(int pageNumber, int pageSize);
        Task<IEnumerable<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate);
        Task<TEntity> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate);
        Task<int> CountAsync(Expression<Func<TEntity, bool>> predicate = null);
        
        // 事务支持
        Task<TResult> ExecuteInTransactionAsync<TResult>(Func<Task<TResult>> operation);
        Task ExecuteInTransactionAsync(Func<Task> operation);
        
        // 批量操作
        Task<int> UpdateRangeAsync(IEnumerable<TEntity> entities);
        Task<int> DeleteRangeAsync(IEnumerable<TKey> ids);
    }
}