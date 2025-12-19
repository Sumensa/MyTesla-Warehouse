using DB_Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace DB_Core.Models.Repositories
{
    /// <summary>
    /// 业务仓储基类，提供通用的仓储操作
    /// 所有业务仓储都应该继承此基类以确保一致性
    /// </summary>
    /// <typeparam name="TEntity">实体类型</typeparam>
    /// <typeparam name="TKey">主键类型</typeparam>
    public abstract class BaseRepository<TEntity, TKey> : IGenericRepository<TEntity, TKey>
        where TEntity : class
    {
        protected readonly IGenericRepository<TEntity, TKey> _genericRepository;

        protected BaseRepository(IGenericRepository<TEntity, TKey> genericRepository)
        {
            _genericRepository = genericRepository ?? throw new ArgumentNullException(nameof(genericRepository));
        }

        #region IGenericRepository Implementation

        public virtual Task<TEntity> GetByIdAsync(TKey id)
        {
            return _genericRepository.GetByIdAsync(id);
        }

        public virtual Task<IEnumerable<TEntity>> GetAllAsync()
        {
            return _genericRepository.GetAllAsync();
        }

        public virtual Task<TKey> AddAsync(TEntity entity)
        {
            return _genericRepository.AddAsync(entity);
        }

        public virtual Task<int> AddRangeAsync(IEnumerable<TEntity> entities)
        {
            return _genericRepository.AddRangeAsync(entities);
        }

        public virtual Task<bool> UpdateAsync(TEntity entity)
        {
            return _genericRepository.UpdateAsync(entity);
        }

        public virtual Task<bool> DeleteAsync(TKey id)
        {
            return _genericRepository.DeleteAsync(id);
        }

        public virtual Task<bool> SoftDeleteAsync(TKey id)
        {
            return _genericRepository.SoftDeleteAsync(id);
        }

        public virtual Task<IEnumerable<TEntity>> GetPagedAsync(int pageNumber, int pageSize)
        {
            return _genericRepository.GetPagedAsync(pageNumber, pageSize);
        }

        public virtual Task<IEnumerable<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate)
        {
            return _genericRepository.FindAsync(predicate);
        }

        public virtual Task<TEntity> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate)
        {
            return _genericRepository.FirstOrDefaultAsync(predicate);
        }

        public virtual Task<int> CountAsync(Expression<Func<TEntity, bool>> predicate = null)
        {
            return _genericRepository.CountAsync(predicate);
        }

        public virtual Task<TResult> ExecuteInTransactionAsync<TResult>(Func<Task<TResult>> operation)
        {
            return _genericRepository.ExecuteInTransactionAsync(operation);
        }

        public virtual Task ExecuteInTransactionAsync(Func<Task> operation)
        {
            return _genericRepository.ExecuteInTransactionAsync(operation);
        }

        public virtual Task<int> UpdateRangeAsync(IEnumerable<TEntity> entities)
        {
            return _genericRepository.UpdateRangeAsync(entities);
        }

        public virtual Task<int> DeleteRangeAsync(IEnumerable<TKey> ids)
        {
            return _genericRepository.DeleteRangeAsync(ids);
        }

        #endregion
    }
}