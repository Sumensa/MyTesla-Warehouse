# DB_Core 数据库操作类库

基于Dapper的轻量级ORM框架，支持多种数据库的泛型CRUD操作。

## 特性

- ✅ 基于Dapper，性能优异
- ✅ 支持多种数据库（MySQL、PostgreSQL、SQLite、SQL Server）
- ✅ 泛型仓储模式，类型安全
- ✅ 依赖注入支持
- ✅ 事务支持
- ✅ 软删除支持
- ✅ 分页查询
- ✅ 批量操作
- ✅ 特性标记（表名、主键、列名）
- ✅ 灵活的ID生成策略（自增ID、GUID等）
- ✅ 自动表创建

## 支持的数据库

- MySQL
- PostgreSQL  
- SQLite
- SQL Server

## 快速开始

### 1. 安装依赖

```xml
<PackageReference Include="Dapper" Version="2.1.66" />
<PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="6.0.0" />
<PackageReference Include="Microsoft.Extensions.Configuration" Version="6.0.1" />
<PackageReference Include="Microsoft.Extensions.Configuration.Json" Version="6.0.1" />
```

### 2. 定义实体类

```csharp
using DB_Core.Attributes;
using DB_Core.Models;

[Table("Users")]
public class User : BaseEntity
{
    [Key]
    public int Id { get; set; }
    
    [Column("user_name")]
    public string Name { get; set; }
    
    [Column("email")]
    public string Email { get; set; }
}
```

### 3. 配置依赖注入

```csharp
using DB_Core.Configurations;
using DB_Core.Enums;

var services = new ServiceCollection();

// 添加数据库服务
services.AddDatabaseServices(
    DatabaseType.MySQL,
    "Server=localhost;Database=testdb;Uid=root;Pwd=password;"
);

// 添加泛型仓储
services.AddGenericRepository<User, int>();

var serviceProvider = services.BuildServiceProvider();
```

### 4. 使用仓储

```csharp
var userRepository = serviceProvider.GetService<IGenericRepository<User, int>>();

// 创建用户
var user = new User { Name = "张三", Email = "zhangsan@example.com" };
var userId = await userRepository.AddAsync(user);

// 查询用户
var foundUser = await userRepository.GetByIdAsync(userId);

// 更新用户
foundUser.Name = "李四";
await userRepository.UpdateAsync(foundUser);

// 删除用户
await userRepository.SoftDeleteAsync(userId);
```

## 特性说明

### 实体特性

- `[Table("表名")]` - 指定数据库表名
- `[Key]` - 标记主键属性
- `[Column("列名")]` - 指定数据库列名
- `[Column(Ignore = true)]` - 忽略该属性，不映射到数据库

### 基础实体类

所有实体类建议继承 `BaseEntity`，包含以下通用属性：

- `CreatedAt` - 创建时间
- `UpdatedAt` - 更新时间  
- `IsDeleted` - 软删除标记

### ID生成策略

### IGenericRepository<TEntity, TKey>

#### 基础CRUD操作

- `GetByIdAsync(TKey id)` - 根据ID查询
- `GetAllAsync()` - 查询所有记录
- `AddAsync(TEntity entity)` - 添加单条记录
- `AddRangeAsync(IEnumerable<TEntity> entities)` - 批量添加
- `UpdateAsync(TEntity entity)` - 更新记录
- `DeleteAsync(TKey id)` - 硬删除
- `SoftDeleteAsync(TKey id)` - 软删除

#### 查询操作

- `GetPagedAsync(int pageNumber, int pageSize)` - 分页查询
- `FindAsync(Expression<Func<TEntity, bool>> predicate)` - 条件查询
- `FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate)` - 查询第一条
- `CountAsync(Expression<Func<TEntity, bool>> predicate)` - 统计数量

#### 事务操作

- `ExecuteInTransactionAsync<TResult>(Func<Task<TResult>> operation)` - 执行事务
- `ExecuteInTransactionAsync(Func<Task> operation)` - 执行事务（无返回值）

#### 批量操作

- `UpdateRangeAsync(IEnumerable<TEntity> entities)` - 批量更新
- `DeleteRangeAsync(IEnumerable<TKey> ids)` - 批量删除

## 事务示例

```csharp
await userRepository.ExecuteInTransactionAsync(async () =>
{
    var user1 = new User { Name = "用户1", Email = "user1@example.com" };
    var user2 = new User { Name = "用户2", Email = "user2@example.com" };
    
    await userRepository.AddAsync(user1);
    await userRepository.AddAsync(user2);
    
    // 如果任何操作失败，整个事务会回滚
});
```

## 分页查询示例

```csharp
// 获取第1页，每页10条记录
var users = await userRepository.GetPagedAsync(1, 10);

// 获取总数量
var totalCount = await userRepository.CountAsync();
```

## 注意事项

1. 所有实体类都应该有主键，并使用 `[Key]` 特性标记
2. 建议继承 `BaseEntity` 以获得通用属性
3. 使用软删除时，查询会自动过滤已删除的记录
4. 事务操作确保数据一致性
5. 批量操作提高性能，减少数据库往返次数

## 扩展

如需添加新的数据库支持，需要：

1. 在 `DatabaseType` 枚举中添加新类型
2. 实现 `ISqlDialect` 接口
3. 在 `ServiceCollectionExtensions` 中注册新的方言

## 许可证

MIT License 