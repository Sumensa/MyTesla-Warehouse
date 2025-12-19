using DB_Core.Interfaces;
using DB_Core.Factories;
using DB_Core.SqlDialects;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace DB_Core.Repositories
{
    /// <summary>
    /// Unit of Work implementation for managing database transactions
    /// </summary>
    public class UnitOfWork : IUnitOfWork
    {
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly ISqlDialect _sqlDialect;
        private readonly Dictionary<Type, object> _repositories;
        private IDbConnection _connection;
        private IDbTransaction _transaction;
        private bool _disposed = false;

        public UnitOfWork(IDbConnectionFactory connectionFactory, ISqlDialect sqlDialect)
        {
            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
            _sqlDialect = sqlDialect ?? throw new ArgumentNullException(nameof(sqlDialect));
            _repositories = new Dictionary<Type, object>();
        }

        public IGenericRepository<TEntity, TKey> GetRepository<TEntity, TKey>()
            where TEntity : class
        {
            var type = typeof(TEntity);
            
            if (_repositories.ContainsKey(type))
            {
                return (IGenericRepository<TEntity, TKey>)_repositories[type];
            }

            var repository = new GenericRepository<TEntity, TKey>(_connectionFactory, _sqlDialect);
            _repositories[type] = repository;
            
            return repository;
        }

        public IGenericRepository<TEntity, string> GetRepository<TEntity>()
            where TEntity : class
        {
            return GetRepository<TEntity, string>();
        }

        public async Task<int> SaveChangesAsync()
        {
            // In this implementation, changes are saved immediately by repositories
            // This method is here for interface compatibility
            return await Task.FromResult(0);
        }

        public async Task BeginTransactionAsync()
        {
            if (_connection == null)
            {
                _connection = _connectionFactory.CreateConnection();
                _connection.Open();
            }

            if (_transaction == null)
            {
                _transaction = _connection.BeginTransaction();
            }

            await Task.CompletedTask;
        }

        public async Task CommitTransactionAsync()
        {
            if (_transaction != null)
            {
                _transaction.Commit();
                _transaction.Dispose();
                _transaction = null;
            }

            await Task.CompletedTask;
        }

        public async Task RollbackTransactionAsync()
        {
            if (_transaction != null)
            {
                _transaction.Rollback();
                _transaction.Dispose();
                _transaction = null;
            }

            await Task.CompletedTask;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed && disposing)
            {
                if (_transaction != null)
                {
                    _transaction.Dispose();
                    _transaction = null;
                }

                if (_connection != null)
                {
                    _connection.Dispose();
                    _connection = null;
                }

                _repositories.Clear();
                _disposed = true;
            }
        }
    }
}