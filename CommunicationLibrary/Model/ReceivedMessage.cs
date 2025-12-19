using Common.UtilitiesLibrary.Const;
using Common.UtilitiesLibrary.Extension;
using CommunityToolkit.Mvvm.Messaging;
using System.Collections.Generic;

namespace CommunicationLibrary.Model
{
    /// <summary>
    /// RTU协议接收到报文
    /// </summary>
    public class ReceivedMessage
    {
        /// <summary>
        /// 数据长度
        /// </summary>
        public byte DataLength { get; set; }

        /// <summary>
        /// 寄存器数据
        /// </summary>
        public List<byte[]> RegisterData { get; set; }

        /// <summary>
        /// 报文
        /// </summary>
        public byte[] Message { get; }

        /// <summary>
        /// 构造方法统一处理接收到的报文
        /// </summary>
        /// <param name="message">报文</param>
        /// <param name="protocol">协议类型</param>
        public ReceivedMessage(byte[] message, ProtocolType protocol)
        {
            Message = message;
            byte code;

            switch (protocol)
            {
                case ProtocolType.Tcp:
                    code = message[7];
                    break;
                default:
                    code = message[1];
                    break;
            }

            if (code > 80)
            {
                //NotifyHelper.Instance.Warning(string.Format("收到故障信息\n{0}", ((FaultCode)code).ToString()));
                WeakReferenceMessenger.Default.Send(
                    new ErrorNotificationMessage(string.Format("收到故障信息\n{0}", ((FaultCode)code).ToString())));
                return;
            }

            RegisterData = new List<byte[]>();

            switch (protocol)
            {
                case ProtocolType.Tcp:
                    DataLength = message[8];
                    // 只有当DataLength大于0时才解析寄存器数据
                    if (DataLength > 0)
                    {
                        ParseRegisterData(message, 9, DataLength);
                    }
                    break;
                default:
                    DataLength = message[2];
                    // 只有当DataLength大于0时才解析寄存器数据
                    if (DataLength > 0)
                    {
                        ParseRegisterData(message, 3, DataLength);
                    }
                    break;
            }
        }

        private void ParseRegisterData(byte[] message, int startIndex, byte dataLength)
        {
            // 确保有足够的数据来解析
            if (message.Length < startIndex + dataLength)
            {
                return;
            }
            
            for (int i = 0; i < dataLength / 2; i++)
            {
                // 确保不会超出数组边界
                if (startIndex + i * 2 + 1 >= message.Length)
                {
                    break;
                }
                
                byte[] register = new byte[2];
                register[0] = message[startIndex + i * 2];
                register[1] = message[startIndex + i * 2 + 1];
                RegisterData.Add(register);
            }
        }
    }
}