# Interfaces (接口) 组织结构

本目录包含所有业务相关的接口定义，按功能模块组织。

## 目录结构

### Services 服务接口
- `IDeviceService.cs` - 设备管理服务接口
- `IAnalysisService.cs` - 数据分析服务接口
- `IMonitoringService.cs` - 监控服务接口

### Repositories 仓储接口
- `IDeviceRepository.cs` - 设备仓储接口
- `IDataPointRepository.cs` - 数据点仓储接口
- `IHistoricalDataRepository.cs` - 历史数据仓储接口
- `IDataRetentionPolicyRepository.cs` - 数据保留策略仓储接口

### Communication 通信接口
- `ICommunicationProtocol.cs` - 通信协议统一接口
- `ICommunicationProtocolFactory.cs` - 通信协议工厂接口

## 命名空间规范

- 服务接口: `DB_Core.Models.Interfaces.Services`
- 仓储接口: `DB_Core.Models.Interfaces.Repositories`
- 通信接口: `DB_Core.Models.Interfaces.Communication`

## 设计原则

1. **继承基础接口**: 仓储接口继承自 `DB_Core.Interfaces.IGenericRepository<T, TKey>`
2. **异步优先**: 所有I/O操作使用异步方法
3. **事件驱动**: 通信和监控接口支持事件通知
4. **泛型支持**: 合理使用泛型提高代码复用性
5. **文档完整**: 每个方法都有详细的中文注释

## 接口职责

### 服务接口 (Services)
- **IDeviceService**: 设备的CRUD操作和业务逻辑
- **IAnalysisService**: 历史数据分析和统计计算
- **IMonitoringService**: 实时数据监控和设备状态管理

### 仓储接口 (Repositories)
- **IDeviceRepository**: 设备数据的持久化操作
- **IDataPointRepository**: 数据点的持久化操作
- **IHistoricalDataRepository**: 历史数据的持久化操作
- **IDataRetentionPolicyRepository**: 数据保留策略的持久化操作

### 通信接口 (Communication)
- **ICommunicationProtocol**: 统一的设备通信协议接口
- **ICommunicationProtocolFactory**: 通信协议的创建和管理

## 使用说明

1. **依赖注入**: 所有接口都应该通过依赖注入容器注册和解析
2. **异常处理**: 实现类应该处理异常并返回适当的结果
3. **事务支持**: 仓储接口的实现应该支持数据库事务
4. **配置驱动**: 通信接口支持通过配置字符串进行初始化