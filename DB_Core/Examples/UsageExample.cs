using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using DB_Core.Enums;
using DB_Core.Interfaces;
using DB_Core.Configurations;
using System.Linq;

namespace DB_Core.Examples
{
    /// <summary>
    /// 使用示例类
    /// </summary>
    public class UsageExample
    {
        private readonly IServiceProvider _serviceProvider;

        public UsageExample()
        {
            // 配置依赖注入
            var services = new ServiceCollection();
            
            // 添加数据库服务
            services.AddDatabaseServices(
                DatabaseType.MySQL,
                "Server=localhost;Database=testdb;Uid=root;Pwd=password;"
            );
            
            // 添加泛型仓储
            //services.AddGenericRepository<User, int>();
            
            _serviceProvider = services.BuildServiceProvider();
        }

        ///// <summary>
        ///// 基础CRUD操作示例
        ///// </summary>
        //public async Task BasicCrudExample()
        //{
        //    var userRepository = _serviceProvider.GetService<IGenericRepository<User, int>>();

        //    // 创建用户
        //    var newUser = new User
        //    {
        //        Name = "张三",
        //        Email = "zhangsan@example.com"
        //    };
            
        //    var userId = await userRepository.AddAsync(newUser);
        //    Console.WriteLine($"创建用户成功，ID: {userId}");

        //    // 查询用户
        //    var user = await userRepository.GetByIdAsync(userId);
        //    Console.WriteLine($"查询用户: {user.Name} - {user.Email}");

        //    // 更新用户
        //    user.Name = "李四";
        //    var updateResult = await userRepository.UpdateAsync(user);
        //    Console.WriteLine($"更新用户结果: {updateResult}");

        //    // 分页查询
        //    var users = await userRepository.GetPagedAsync(1, 10);
        //    Console.WriteLine($"分页查询结果数量: {users.Count()}");

        //    // 软删除
        //    var deleteResult = await userRepository.SoftDeleteAsync(userId);
        //    Console.WriteLine($"软删除结果: {deleteResult}");
        //}

        ///// <summary>
        ///// 事务操作示例
        ///// </summary>
        //public async Task TransactionExample()
        //{
        //    var userRepository = _serviceProvider.GetService<IGenericRepository<User, int>>();

        //    await userRepository.ExecuteInTransactionAsync(async () =>
        //    {
        //        // 创建多个用户
        //        var users = new List<User>
        //        {
        //            new User { Name = "用户1", Email = "user1@example.com" },
        //            new User { Name = "用户2", Email = "user2@example.com" },
        //            new User { Name = "用户3", Email = "user3@example.com" }
        //        };

        //        await userRepository.AddRangeAsync(users);
        //        Console.WriteLine("事务中创建了3个用户");
        //    });
        //}

        ///// <summary>
        ///// 批量操作示例
        ///// </summary>
        //public async Task BatchOperationExample()
        //{
        //    var userRepository = _serviceProvider.GetService<IGenericRepository<User, int>>();

        //    // 批量创建用户
        //    var users = new List<User>();
        //    for (int i = 1; i <= 100; i++)
        //    {
        //        users.Add(new User
        //        {
        //            Name = $"用户{i}",
        //            Email = $"user{i}@example.com"
        //        });
        //    }

        //    var addCount = await userRepository.AddRangeAsync(users);
        //    Console.WriteLine($"批量创建了 {addCount} 个用户");

        //    // 统计用户数量
        //    var totalCount = await userRepository.CountAsync();
        //    Console.WriteLine($"总用户数量: {totalCount}");
        //}
    }
} 