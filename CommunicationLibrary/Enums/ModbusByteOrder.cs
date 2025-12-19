namespace CommunicationLibrary.Enums
{
    /// <summary>
    /// Modbus字节序枚举，支持不同的寄存器和字节排列方式
    /// </summary>
    public enum ModbusByteOrder
    {
        /// <summary>
        /// ABCD - 大端字节序，高字在前
        /// 32位数据：[A][B][C][D] -> 寄存器1:[A][B], 寄存器2:[C][D]
        /// </summary>
        ABCD = 0,
        
        /// <summary>
        /// CDAB - 小端字节序，低字在前
        /// 32位数据：[A][B][C][D] -> 寄存器1:[C][D], 寄存器2:[A][B]
        /// </summary>
        CDAB = 1,
        
        /// <summary>
        /// BADC - 大端字序，小端字节序
        /// 32位数据：[A][B][C][D] -> 寄存器1:[B][A], 寄存器2:[D][C]
        /// </summary>
        BADC = 2,
        
        /// <summary>
        /// DCBA - 小端字序，小端字节序
        /// 32位数据：[A][B][C][D] -> 寄存器1:[D][C], 寄存器2:[B][A]
        /// </summary>
        DCBA = 3
    }
}