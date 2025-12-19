using Common.UtilitiesLibrary.Const;
using Common.UtilitiesLibrary.Extension;
using System;
using System.Collections.Generic;

namespace CommunicationLibrary.Model
{
    /// <summary>
    /// 预置报文
    /// </summary>
    public class WriteMessage
    {
        /// <summary>
        /// 从机地址
        /// </summary>
        public byte Slave { get; set; }

        /// <summary>
        /// 寄存器地址
        /// </summary>
        public ushort Address { get; set; }

        /// <summary>
        /// 寄存器值
        /// </summary>
        public ushort Value { get; set; }

        /// <summary>
        /// 协议类型
        /// </summary>
        public ProtocolType Protocol { get; set; }

        /// <summary>
        /// 功能码
        /// </summary>
        public FunctionType Function { get; set; }

        /// <summary>
        /// CRC大小端
        /// </summary>
        public Endian Endian { get; set; }

        /// <summary>
        /// 报文字节数组
        /// </summary>
        public byte[] Message
        {
            get
            {
                List<byte> message;

                switch (Protocol)
                {
                    case ProtocolType.Rtu:
                        message = CreateRtuMessage();
                        break;
                    default:
                        message = CreateTcpMessage();
                        break;
                }

                return message.ToArray();
            }
        }

        /// <summary>
        /// 创建TCP协议报文
        /// </summary>
        /// <returns>TCP协议报文</returns>
        private List<byte> CreateTcpMessage()
        {
            List<byte> message = new List<byte>();
            message.AddRange(((ushort)new Random().Next(ushort.MaxValue)).ToBytes());
            message.AddRange(((ushort)0).ToBytes());
            ushort length = (ushort)(Function == FunctionType.WriteMultiple ? 9 : 6);
            message.AddRange(length.ToBytes());
            message.Add(Slave);
            message.Add((byte)Function);
            message.AddRange(Address.ToBytes());
            if (Function == FunctionType.WriteMultiple)
            {
                message.AddRange(((ushort)1).ToBytes());
                message.Add(2);
            }

            message.AddRange(Value.ToBytes());
            return message;
        }

        /// <summary>
        /// 创建RTU协议报文
        /// </summary>
        /// <returns>RTU协议报文</returns>
        private List<byte> CreateRtuMessage()
        {
            List<byte> message = new List<byte>
            {
                Slave,
                (byte)Function
            };

            message.AddRange(Address.ToBytes());
            if (Function == FunctionType.WriteMultiple)
            {
                message.AddRange(((ushort)1).ToBytes());
                message.Add(2);
            }

            message.AddRange(Value.ToBytes());
            message.AddRange(message.ToArray().CalculateCrc(Endian));
            return message;
        }
    }
}