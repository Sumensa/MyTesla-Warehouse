namespace Common.UtilitiesLibrary.Const
{
    /// <summary>
    /// 功能方法
    /// </summary>
    public enum FunctionType : byte
    {
        /// <summary>
        /// 读线圈
        /// </summary>
        ReadCoils = 0x01,

        /// <summary>
        /// 读离散输入
        /// </summary>
        ReadDiscreteInputs = 0x02,

        /// <summary>
        /// 读保持寄存器
        /// </summary>
        ReadHolding = 0x03,
        
        /// <summary>
        /// 读保持寄存器 (别名)
        /// </summary>
        ReadHoldingRegisters = 0x03,

        /// <summary>
        /// 读输入寄存器
        /// </summary>
        ReadInput = 0x04,
        
        /// <summary>
        /// 读输入寄存器 (别名)
        /// </summary>
        ReadInputRegisters = 0x04,

        /// <summary>
        /// 写单个线圈
        /// </summary>
        WriteSingleCoil = 0x05,

        /// <summary>
        /// 预置单个寄存器
        /// </summary>
        WriteSingle = 0x06,
        
        /// <summary>
        /// 预置单个寄存器 (别名)
        /// </summary>
        WriteSingleRegister = 0x06,

        /// <summary>
        /// 写多个线圈
        /// </summary>
        WriteMultipleCoils = 0x0F,

        /// <summary>
        /// 预置多个寄存器
        /// </summary>
        WriteMultiple = 0x10,
        
        /// <summary>
        /// 预置多个寄存器 (别名)
        /// </summary>
        WriteMultipleRegisters = 0x10
    }
}