namespace DB_Core.Models.Enums
{
    /// <summary>
    /// 权限操作类型枚举
    /// </summary>
    public enum PermissionAction
    {
        /// <summary>
        /// 查看/读取
        /// </summary>
        View = 0,
        
        /// <summary>
        /// 创建/添加
        /// </summary>
        Create = 1,
        
        /// <summary>
        /// 编辑/修改
        /// </summary>
        Edit = 2,
        
        /// <summary>
        /// 删除
        /// </summary>
        Delete = 3,
        
        /// <summary>
        /// 执行/操作
        /// </summary>
        Execute = 4,
        
        /// <summary>
        /// 管理/配置
        /// </summary>
        Manage = 5,
        
        /// <summary>
        /// 导出
        /// </summary>
        Export = 6,
        
        /// <summary>
        /// 导入
        /// </summary>
        Import = 7
    }
}