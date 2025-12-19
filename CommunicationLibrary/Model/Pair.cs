namespace CommunicationLibrary.Model
{
    /// <summary>
    /// 键值对
    /// </summary>
    /// <typeparam name="TKey">键泛型</typeparam>
    /// <typeparam name="TValue">值泛型</typeparam>
    public class Pair<TKey, TValue>
    {
        /// <summary>
        /// 键
        /// </summary>
        public TKey Key { get; private set; }

        /// <summary>
        /// 值
        /// </summary>
        public TValue Value { get; private set; }

        /// <summary>
        /// 初始化键值对
        /// </summary>
        /// <param name="key">键</param>
        /// <param name="value">值</param>
        public Pair(TKey key, TValue value)
        {
            Key = key;
            Value = value;
        }
    }
}