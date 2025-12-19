namespace Common.UtilitiesLibrary.Const
{
    /// <summary>
    /// 套接字状态
    /// </summary>
    public enum SocketStatus : byte
    {
        /// <summary>
        /// 正常
        /// </summary>
        Normal,

        /// <summary>
        /// 连接中
        /// </summary>
        Connecting,

        /// <summary>
        /// 已连接
        /// </summary>
        Connected
    }
}