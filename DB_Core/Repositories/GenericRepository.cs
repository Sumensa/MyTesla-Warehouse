// Repositories/GenericRepository.cs
using Dapper;
using DB_Core.Factories;
using DB_Core.Interfaces;
using DB_Core.SqlDialects;
using DB_Core.Attributes;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading.Tasks;

namespace DB_Core.Repositories
{
    /// <summary>
    /// 在 Startup.cs 或服务注册处
    ///  services.AddScoped(typeof(IGenericRepository<,>), typeof(GenericRepository<,>));
    ///  在服务类中直接注入
    ///  public class UserService
    ///  {
    ///  private readonly IGenericRepository<User, int> _userRepository;
    ///  public UserService(IGenericRepository<User, int> userRepository)
    ///    {
    ///      _userRepository = userRepository;
    ///  }
    ///      public async Task<User> GetUserByIdAsync(int id)
    ///   {
    ///          return await _userRepository.GetByIdAsync(id);
    ///   }
    ///  }
    /// </summary>
    /// <typeparam name="TEntity"></typeparam>
    /// <typeparam name="TKey"></typeparam>
    public class GenericRepository<TEntity, TKey> : IGenericRepository<TEntity, TKey>
        where TEntity : class
    {
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly ISqlDialect _sqlDialect;
        private readonly string _tableName;
        private readonly string _keyColumnName;

        public GenericRepository(IDbConnectionFactory connectionFactory, ISqlDialect sqlDialect)
        {
            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
            _sqlDialect = sqlDialect ?? throw new ArgumentNullException(nameof(sqlDialect));
            _tableName = DB_Core.Helpers.EntityHelper.GetTableName<TEntity>();
            _keyColumnName = DB_Core.Helpers.EntityHelper.GetColumnName(DB_Core.Helpers.EntityHelper.GetKeyProperty<TEntity>());
        }

        public async Task<TEntity> GetByIdAsync(TKey id)
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                var properties = DB_Core.Helpers.EntityHelper.GetProperties<TEntity>().ToList();
                var columns = properties.Select(p => $"{DB_Core.Helpers.EntityHelper.GetColumnName(p)} as {p.Name}").ToList();
                var columnList = string.Join(", ", columns);
                var sql = $"SELECT {columnList} FROM {_tableName} WHERE {_keyColumnName} = @Id AND IsDeleted = 0";
                return await connection.QueryFirstOrDefaultAsync<TEntity>(sql, new { Id = id });
            }
        }

        public async Task<IEnumerable<TEntity>> GetAllAsync()
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                var properties = DB_Core.Helpers.EntityHelper.GetProperties<TEntity>().ToList();
                var columns = properties.Select(p => $"{DB_Core.Helpers.EntityHelper.GetColumnName(p)} as {p.Name}").ToList();
                var columnList = string.Join(", ", columns);
                var sql = $"SELECT {columnList} FROM {_tableName} WHERE IsDeleted = 0";
                return await connection.QueryAsync<TEntity>(sql);
            }
        }

        public async Task<TKey> AddAsync(TEntity entity)
        {
            var keyProperty = DB_Core.Helpers.EntityHelper.GetKeyProperty<TEntity>();
            if (keyProperty == null)
                throw new InvalidOperationException($"实体 {typeof(TEntity).Name} 没有定义主键属性");
            
            var keyAttribute = keyProperty.GetCustomAttribute<KeyAttribute>();
            var generationStrategy = keyAttribute?.GenerationStrategy ?? IdGenerationStrategy.AutoIncrement;
            
            // 根据生成策略决定是否包含ID字段
            var properties = DB_Core.Helpers.EntityHelper.GetProperties<TEntity>()
                .Where(p => generationStrategy == IdGenerationStrategy.AutoIncrement 
                    ? DB_Core.Helpers.EntityHelper.GetColumnName(p) != _keyColumnName
                    : true) // 手动生成策略包含所有字段
                .ToList();
            
            var columns = properties.Select(p => DB_Core.Helpers.EntityHelper.GetColumnName(p)).ToList();
            var parameters = properties.Select(p => $"@{p.Name}").ToList();
            
            var columnList = string.Join(", ", columns);
            var parameterList = string.Join(", ", parameters);
            var sql = $"INSERT INTO {_tableName} ({columnList}) VALUES ({parameterList})";
            
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                
                if (typeof(TKey) == typeof(int) && generationStrategy == IdGenerationStrategy.AutoIncrement)
                {
                    // 根据连接类型判断数据库类型
                    var connectionTypeName = connection.GetType().Name.ToLowerInvariant();
                    string idQuery = null;
                    
                    if (connectionTypeName.Contains("sqlite"))
                    {
                        await connection.ExecuteAsync(sql, entity);
                        idQuery = "SELECT last_insert_rowid()";
                    }
                    else if (connectionTypeName.Contains("mysql"))
                    {
                        await connection.ExecuteAsync(sql, entity);
                        idQuery = "SELECT LAST_INSERT_ID()";
                    }
                    else if (connectionTypeName.Contains("postgresql") || connectionTypeName.Contains("npgsql"))
                    {
                        // PostgreSQL 使用 RETURNING 子句
                        var keyColumnName = DB_Core.Helpers.EntityHelper.GetColumnName(keyProperty);
                        sql = $"INSERT INTO {_tableName} ({columnList}) VALUES ({parameterList}) RETURNING {keyColumnName}";
                        var id = await connection.QuerySingleAsync<int>(sql, entity);
                        return (TKey)(object)id;
                    }
                    else
                    {
                        // 默认使用 SQLite 方式
                        await connection.ExecuteAsync(sql, entity);
                        idQuery = "SELECT last_insert_rowid()";
                    }
                    
                    if (idQuery != null)
                    {
                        var id = await connection.QuerySingleAsync<int>(idQuery);
                        return (TKey)(object)id;
                    }
                }
                
                // 非自增ID或非int类型
                await connection.ExecuteAsync(sql, entity);
                return (TKey)keyProperty.GetValue(entity);
            }
        }

        public async Task<int> AddRangeAsync(IEnumerable<TEntity> entities)
        {
            var keyProperty = DB_Core.Helpers.EntityHelper.GetKeyProperty<TEntity>();
            var keyAttribute = keyProperty?.GetCustomAttribute<KeyAttribute>();
            var generationStrategy = keyAttribute?.GenerationStrategy ?? IdGenerationStrategy.AutoIncrement;
            
            // 根据生成策略决定是否包含ID字段
            var properties = DB_Core.Helpers.EntityHelper.GetProperties<TEntity>()
                .Where(p => generationStrategy == IdGenerationStrategy.AutoIncrement 
                    ? DB_Core.Helpers.EntityHelper.GetColumnName(p) != _keyColumnName
                    : true) // 手动生成策略包含所有字段
                .ToList();
            
            var columns = properties.Select(p => DB_Core.Helpers.EntityHelper.GetColumnName(p)).ToList();
            var parameters = properties.Select(p => $"@{p.Name}").ToList();
            
            var columnList = string.Join(", ", columns);
            var parameterList = string.Join(", ", parameters);
            var sql = $"INSERT INTO {_tableName} ({columnList}) VALUES ({parameterList})";
            
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                return await connection.ExecuteAsync(sql, entities);
            }
        }

        public async Task<bool> UpdateAsync(TEntity entity)
        {
            var keyProperty = DB_Core.Helpers.EntityHelper.GetKeyProperty<TEntity>();
            if (keyProperty == null)
                throw new InvalidOperationException($"实体 {typeof(TEntity).Name} 没有定义主键属性");
            
            var keyPropertyName = keyProperty.Name;
            var properties = DB_Core.Helpers.EntityHelper.GetProperties<TEntity>()
                .Where(p => DB_Core.Helpers.EntityHelper.GetColumnName(p) != _keyColumnName)
                .ToList();
            
            var setClauses = properties.Select(p => 
                $"{DB_Core.Helpers.EntityHelper.GetColumnName(p)} = @{p.Name}").ToList();
            var setClause = string.Join(", ", setClauses);
            
            var sql = $"UPDATE {_tableName} SET {setClause} WHERE {_keyColumnName} = @{keyPropertyName}";
            
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                var rowsAffected = await connection.ExecuteAsync(sql, entity);
                return rowsAffected > 0;
            }
        }

        public async Task<bool> DeleteAsync(TKey id)
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                var sql = $"DELETE FROM {_tableName} WHERE {_keyColumnName} = @Id";
                var rowsAffected = await connection.ExecuteAsync(sql, new { Id = id });
                return rowsAffected > 0;
            }
        }

        public async Task<bool> SoftDeleteAsync(TKey id)
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                var sql = $"UPDATE {_tableName} SET IsDeleted = 1, UpdatedAt = @UpdatedAt WHERE {_keyColumnName} = @Id";
                var rowsAffected = await connection.ExecuteAsync(sql, new { Id = id, UpdatedAt = DateTime.Now });
                return rowsAffected > 0;
            }
        }

        public async Task<IEnumerable<TEntity>> GetPagedAsync(int pageNumber, int pageSize)
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                var properties = DB_Core.Helpers.EntityHelper.GetProperties<TEntity>().ToList();
                var columns = properties.Select(p => $"{DB_Core.Helpers.EntityHelper.GetColumnName(p)} as {p.Name}").ToList();
                var columnList = string.Join(", ", columns);
                var sql = $"SELECT {columnList} FROM {_tableName} WHERE IsDeleted = 0 {_sqlDialect.BuildPagingClause(pageNumber, pageSize)}";
                return await connection.QueryAsync<TEntity>(sql);
            }
        }

        public async Task<IEnumerable<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate)
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                var properties = DB_Core.Helpers.EntityHelper.GetProperties<TEntity>().ToList();
                var columns = properties.Select(p => $"{DB_Core.Helpers.EntityHelper.GetColumnName(p)} as {p.Name}").ToList();
                var columnList = string.Join(", ", columns);
                
                var whereClause = "IsDeleted = 0";
                
                if (predicate != null)
                {
                    try
                    {
                        var predicateClause = DB_Core.Helpers.ExpressionHelper.BuildWhereClause(predicate);
                        if (!string.IsNullOrEmpty(predicateClause))
                        {
                            whereClause += $" AND {predicateClause}";
                        }
                    }
                    catch (Exception ex)
                    {
                        // 如果表达式解析失败，回退到内存筛选
                        System.Diagnostics.Debug.WriteLine($"表达式解析失败，回退到内存筛选: {ex.Message}");
                        var allRecords = await connection.QueryAsync<TEntity>($"SELECT {columnList} FROM {_tableName} WHERE IsDeleted = 0");
                        var compiledPredicate = predicate.Compile();
                        return allRecords.Where(compiledPredicate);
                    }
                }
                
                var sql = $"SELECT {columnList} FROM {_tableName} WHERE {whereClause}";
                System.Diagnostics.Debug.WriteLine($"执行SQL: {sql}");
                return await connection.QueryAsync<TEntity>(sql);
            }
        }

        public async Task<TEntity> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate)
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                var properties = DB_Core.Helpers.EntityHelper.GetProperties<TEntity>().ToList();
                var columns = properties.Select(p => $"{DB_Core.Helpers.EntityHelper.GetColumnName(p)} as {p.Name}").ToList();
                var columnList = string.Join(", ", columns);
                
                var whereClause = "IsDeleted = 0";
                
                if (predicate != null)
                {
                    try
                    {
                        var predicateClause = DB_Core.Helpers.ExpressionHelper.BuildWhereClause(predicate);
                        if (!string.IsNullOrEmpty(predicateClause))
                        {
                            whereClause += $" AND {predicateClause}";
                        }
                    }
                    catch (Exception ex)
                    {
                        // 如果表达式解析失败，回退到内存筛选
                        System.Diagnostics.Debug.WriteLine($"表达式解析失败，回退到内存筛选: {ex.Message}");
                        var allRecords = await connection.QueryAsync<TEntity>($"SELECT {columnList} FROM {_tableName} WHERE IsDeleted = 0");
                        var compiledPredicate = predicate.Compile();
                        return allRecords.FirstOrDefault(compiledPredicate);
                    }
                }
                
                var sql = $"SELECT {columnList} FROM {_tableName} WHERE {whereClause} LIMIT 1";
                System.Diagnostics.Debug.WriteLine($"执行SQL: {sql}");
                return await connection.QueryFirstOrDefaultAsync<TEntity>(sql);
            }
        }

        public async Task<int> CountAsync(Expression<Func<TEntity, bool>> predicate = null)
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                var sql = $"SELECT COUNT(*) FROM {_tableName} WHERE IsDeleted = 0";
                return await connection.ExecuteScalarAsync<int>(sql);
            }
        }

        public async Task<TResult> ExecuteInTransactionAsync<TResult>(Func<Task<TResult>> operation)
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var result = await operation();
                        transaction.Commit();
                        return result;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public async Task ExecuteInTransactionAsync(Func<Task> operation)
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        await operation();
                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public async Task<int> UpdateRangeAsync(IEnumerable<TEntity> entities)
        {
            var properties = DB_Core.Helpers.EntityHelper.GetProperties<TEntity>()
                .Where(p => DB_Core.Helpers.EntityHelper.GetColumnName(p) != _keyColumnName)
                .ToList();
            
            var setClauses = properties.Select(p => 
                $"{DB_Core.Helpers.EntityHelper.GetColumnName(p)} = @{p.Name}").ToList();
            var setClause = string.Join(", ", setClauses);
            
            var sql = $"UPDATE {_tableName} SET {setClause} WHERE {_keyColumnName} = @Id";
            
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                return await connection.ExecuteAsync(sql, entities);
            }
        }

        public async Task<int> DeleteRangeAsync(IEnumerable<TKey> ids)
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                var sql = $"DELETE FROM {_tableName} WHERE {_keyColumnName} IN @Ids";
                return await connection.ExecuteAsync(sql, new { Ids = ids });
            }
        }
    }
}