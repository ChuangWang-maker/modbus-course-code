using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using xbd.DataConvertLib;

namespace xbd.ModbusLib
{
    /// <summary>
    /// Modbus读写接口（出自 3.3）
    /// 接口 = 只定形状不定内容：8 行签名一比一对应 8 个功能码（第 2 章抓过的报文）。
    /// 类认领接口（class ModbusRTU : SerialBase, IModbusRW）后必须写满 8 个方法，否则编译报错。
    /// 参数为什么是它们：start/length 用 ushort（0~65535，正好报文里 2 字节）；
    /// slaveId = 报文第 1 字节的从站地址，默认 1（第 2 章抓的请求都是 01 开头）。
    /// </summary>
    public interface IModbusRW
    {
        //FC01 读输出线圈：应答里每个线圈 1 位 → bool[]（报文格式见 2.2 / 速查表）
        OperateResult<bool[]> ReadCoils(ushort start, ushort length, byte slaveId = 1);
        //FC02 读输入线圈：同上，每线圈 1 位 → bool[]（2.3）
        OperateResult<bool[]> ReadInputs(ushort start, ushort length, byte slaveId = 1);
        //FC03 读保持型寄存器：每个寄存器 2 个原始字节 → byte[]（换算数值是调用方的事，2.4）
        OperateResult<byte[]> ReadHoldingRegisters(ushort start, ushort length, byte slaveId = 1);
        //FC04 读输入寄存器：同上 → byte[]（2.5）
        OperateResult<byte[]> ReadInputRegisters(ushort start, ushort length, byte slaveId = 1);

        //↓ 写方法只报告成没成，所以返回不带 <T> 的 OperateResult（没有 Content 可装）
        //FC05 写单个输出线圈：value 用 bool（通/断），报文里才展开成 FF 00 / 00 00（2.6）
        OperateResult WriteSingleCoil(ushort start, bool value, byte slaveId = 1);
        //FC06 写单个寄存器：value 用 byte[]——寄存器值 16 位，报文里固定拆"高字节在前低字节在后"（2.7 里 2000 = 07 D0）
        OperateResult WriteSingleRegister(ushort start, byte[] value, byte slaveId = 1);
        //FC0F 写多个输出线圈：values 是一串 bool（2.8）
        OperateResult WriteMultipleCoils(ushort start, bool[] values, byte slaveId = 1);
        //FC10 写多个寄存器：values 是拼好的一串字节（2.9）
        OperateResult WriteMultipleRegisters(ushort start, byte[] values, byte slaveId = 1);
    }
}
