# DTOs (数据传输对象) 组织结构

本目录包含所有业务相关的数据传输对象，按功能模块组织。

## 目录结构

### 根目录 DTOs
- `ValidationResult.cs` - 通用验证结果
- `BatchCreateResult.cs` - 批量创建操作结果
- `BatchCreateError.cs` - 批量创建错误信息
- `ConfigurationField.cs` - 配置字段定义
- `DataPointConfigTemplate.cs` - 数据点配置模板
- `DeviceConnectionConfig.cs` - 设备连接配置
- `RealTimeDataItem.cs` - 实时数据项

### Communication 子目录
- `ModbusTcpConfig.cs` - ModbusTCP连接配置
- `SerialPortConfig.cs` - 串口连接配置
- `ReadResult.cs` - 数据读取结果
- `WriteResult.cs` - 数据写入结果

## 命名空间规范

- 根目录DTOs: `DB_Core.Models.DTOs`
- Communication DTOs: `DB_Core.Models.DTOs.Communication`

## 使用说明

1. **验证相关**: 使用 `ValidationResult` 进行数据验证结果传递
2. **批量操作**: 使用 `BatchCreateResult` 和 `BatchCreateError` 处理批量操作结果
3. **配置相关**: 使用各种Config类进行设备和连接配置
4. **通信相关**: 使用Communication子目录下的DTOs处理通信协议相关数据传输
5. **实时数据**: 使用 `RealTimeDataItem` 传递实时数据

## 设计原则

1. **单一职责**: 每个DTO只负责特定的数据传输场景
2. **不可变性**: 尽量使用只读属性，通过构造函数或工厂方法创建
3. **验证友好**: 提供静态工厂方法创建成功/失败结果
4. **文档完整**: 每个属性都有详细的中文注释
5. **C# 7.3兼容**: 避免使用新版本C#特性，保持兼容性