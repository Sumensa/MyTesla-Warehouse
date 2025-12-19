using Common.UtilitiesLibrary.Const;
using Common.UtilitiesLibrary.Extension;
using System;
using System.Collections.Generic;
using System.Text;

namespace Common.UtilitiesLibrary.Model
{
    // 新增静态类：直接生成请求报文
    public static class RequestFrameBuilder
    {
        /// <summary>
        /// 直接生成Modbus请求报文（支持TCP/RTU）
        /// </summary>
        public static byte[] BuildRequestFrame(ProtocolType protocol, FunctionType function, byte slaveAddr, ushort registerAddr, ushort registerCount, Endian endian = Endian.Little)
        {
            byte[] frame;
            switch (protocol)
            {
                case ProtocolType.Rtu:
                    frame = new byte[8];
                    frame[0] = slaveAddr;
                    frame[1] = (byte)function;
                    registerAddr.ToBytes().CopyTo(frame, 2);
                    registerCount.ToBytes().CopyTo(frame, 4);
                    byte[] temp = new byte[6];
                    Array.Copy(frame, 0, temp, 0, 6);
                    byte[] crcBytes = temp.CalculateCrc(endian);
                    Array.Copy(crcBytes, 0, frame, 6, crcBytes.Length);
                    break;
                case ProtocolType.Tcp:
                default:
                    frame = new byte[12];
                    ushort index = (ushort)new Random().Next(0, ushort.MaxValue);
                    index.ToBytes().CopyTo(frame, 0);
                    ((ushort)0).ToBytes().CopyTo(frame, 2);
                    ((ushort)6).ToBytes().CopyTo(frame, 4);
                    frame[6] = slaveAddr;
                    frame[7] = (byte)function;
                    registerAddr.ToBytes().CopyTo(frame, 8);
                    registerCount.ToBytes().CopyTo(frame, 10);
                    break;
            }
            return frame;
        }
    }
}
