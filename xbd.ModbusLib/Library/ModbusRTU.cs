using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using xbd.DataConvertLib;

namespace xbd.ModbusLib
{
    //RTU通信类：继承 SerialBase（白得 Open/Close/SendAndReceive），实现 IModbusRW（承诺写满 8 个方法）
    //3.3 由 VS"实现接口"自动生成 8 个 throw 占位桩（按方法名字母序，和接口声明顺序不同）；
    //3.4 填掉前两个桩：ReadCoils（01 读输出线圈）、ReadInputs（02 读输入线圈）——两者结构一模一样，只有功能码不同。
    //3.5 填掉第 3、4 个桩：ReadHoldingRegisters（03 读保持型寄存器 = 4 区）、ReadInputRegisters（04 读输入寄存器 = 3 区）
    //    ——做法：把 ReadCoils 整段复制过来，只改"和寄存器有关"的四处（代码里标了 改动1~改动4）。
    //3.6 填掉第 5 个桩：WriteSingleCoil（05 写单输出线圈）。老师这节是手敲 + 逐行粘贴；后三步和读方法不同
//    ——长度用 sendCommand.Count，第五步用 GetByteArrayEquals 比对"应答 = 请求"，返回不带尖括号的 OperateResult。
//⚠️ 3.6 视频结尾老师留了一处编译错误（CreateFailResult(result)），工程里已改正并留注释，见方法最外层 else。
//3.7 填掉第 6 个桩：WriteSingleRegister（06 写单寄存器）。把 WriteSingleCoil 整段复制，改功能码、写入值换成
//    AddRange(value)；方法开头多了一道入参检查（value 必须正好 2 字节）。老师两处旧笔误这里原样复制着，工程同 3.6 的改法。
//3.8 填掉第 7 个桩：WriteMultipleCoils（0F 写多输出线圈）。老师全程手敲：bool[] 先用 GetByteArrayFromBoolArray 打包，
//    请求 9+N 字节、应答固定 8 字节、第五步只比前 6 字节（Take(6)）。这节没有入参检查（空数组会抛异常）。
//3.9 填掉第 8 个桩：WriteMultipleRegisters（10 写多个寄存器）。把 0F 整段复制：去掉打包、数量 = values.Length / 2、
//    字节计数 = values.Length；开头加入参检查（必须是 2 的倍数）。后半段和 0F 逐行相同。
//3.10 新增第 9 个方法：WriteRegisterBit（写寄存器的某一位）。不在 IModbusRW 接口里，不对应功能码——
//    读（03，调 ReadHoldingRegisters）→ 改那一位（SetbitValue）→ 写（06，调 WriteSingleRegister），地址写成 "寄存器.位"。
//到此 9 个方法全部填完，没有占位桩了。
//老师留下的未修笔误汇总（工程里都已改正并留 ⚠️ 注释）：3.6/3.7 里的 CreateFailResult(result)。
    public class ModbusRTU : SerialBase, IModbusRW
    {
        /// <summary>
        /// 01 读输出线圈（出自 3.4）——第一个真方法！
        /// 五步：①拼接报文 → ②发送 → ③接收 → ④验证报文（长度+CRC）→ ⑤解析报文（字节→布尔数组）
        /// </summary>
        public OperateResult<bool[]> ReadCoils(ushort start, ushort length, byte slaveId = 1)
        {
            //发送报文格式（第 2 章抓过的那条）：
            //从站地址 + 功能码 + 起始线圈地址 + 线圈数量 + CRC
            //例：01        01         00 00          00 0A     BC 0D（读 1 号从站从 0 开始的 10 个线圈）

            //第一步：拼接报文——一个一个字节往 List 里装，装完的顺序 = 线上传输顺序
            List<byte> sendCommand = new List<byte>();
            sendCommand.Add(slaveId);                       //字节1：从站地址（报文第 1 字节）
            sendCommand.Add(0x01);                          //字节2：功能码 01 = 读输出线圈
            sendCommand.Add((byte)(start / 256));           //字节3：起始地址高字节（start÷256 的整数部分）
            sendCommand.Add((byte)(start % 256));           //字节4：起始地址低字节（start÷256 的余数）→ 多字节高位在前
            sendCommand.Add((byte)(length / 256));          //字节5：线圈数量高字节
            sendCommand.Add((byte)(length % 256));          //字节6：线圈数量低字节
            sendCommand.AddRange(CRC16(sendCommand.ToArray(), sendCommand.Count));
            //      ↑字节7~8：对前 6 个字节算 CRC16，一次追加两个字节（CRC 低位在前，见第 2 章验证）

            //第二步：发送报文——交给 3.2 的通用管道（发出去 + 等应答 + 超时兜底都在那里）
            //第三步：接收报文——收到的原始应答（还没解析没校验）装在 result.Content 里
            OperateResult<byte[]> result = SendAndReceive(sendCommand.ToArray());

            //先算好：length 个线圈的状态要占几个字节？（每字节装 8 个线圈，装不满就算 1 个）
            //例：length=10 → 10%8≠0 → 10/8=1 → 1+1=2 字节（应答"02 55 01"里的"2"就是它）
            int byteLength = length % 8 == 0 ? length / 8 : length / 8 + 1;

            if (result.IsSuccess)
            {
                //第四步：验证报文——从站的话还没经检查，先验两样：长度对不对 + CRC 过不过
                //应答固定 5 字节（从站地址1+功能码1+字节数1+CRC2）+ 数据 byteLength 字节
                //例：01 01 02 55 01 47 6C 共 7 字节 = 5 + 2 ✓
                if (result.Content.Length == 5 + byteLength && CheckCRC(result.Content))
                {
                    //第五步：解析报文
                    //Skip(3)：跳过开头 3 个字节（从站地址、功能码、字节数计数），Take(byteLength)：拿走数据段
                    byte[] data = result.Content.Skip(3).Take(byteLength).ToArray();

                    //字节 → 布尔数组：每个字节的最低位是线圈 0（低位在前，第 2 章的规矩）；
                    //.Take(length)：最后一个字节里可能有多余的位（2 字节=16 位，只要前 10 位）
                    return OperateResult.CreateSuccessResult(BitLib.GetBitArrayFromByteArray(data).Take(length).ToArray());
                }
                else
                {
                    //长度不对或 CRC 不过：Message 里把收到的报文转成十六进制字符串，方便对着排查
                    //字符串照视频原样：半角冒号 + 一个空格（3.4 时误抄成全角"："，已更正；只是提示文字，不影响逻辑）
                    return OperateResult.CreateFailResult<bool[]>("返回报文错误: " + BitConverter.ToString(result.Content));
                }
            }
            else
            {
                //通信本身没成（比如"请求超时"）：用重载把原结果的 ErrorCode/Message 原样搬进 bool[] 版失败结果
                return OperateResult.CreateFailResult<bool[]>(result);
            }
        }

        /// <summary>
        /// 02 读输入线圈（出自 3.4）——和 ReadCoils 结构一模一样，只有两处不同：功能码 0x02、注释里的字
        /// </summary>
        public OperateResult<bool[]> ReadInputs(ushort start, ushort length, byte slaveId = 1)
        {
            //发送报文格式：
            //从站地址 + 功能码 + 起始线圈地址 + 线圈数量 + CRC

            //第一步：拼接报文
            List<byte> sendCommand = new List<byte>();
            sendCommand.Add(slaveId);                       //字节1：从站地址
            sendCommand.Add(0x02);                          //字节2：功能码 02 = 读输入线圈（与 01 唯一的实质区别）
            sendCommand.Add((byte)(start / 256));           //字节3：起始地址高字节
            sendCommand.Add((byte)(start % 256));           //字节4：起始地址低字节
            sendCommand.Add((byte)(length / 256));          //字节5：线圈数量高字节
            sendCommand.Add((byte)(length % 256));          //字节6：线圈数量低字节
            sendCommand.AddRange(CRC16(sendCommand.ToArray(), sendCommand.Count));  //字节7~8：CRC

            //第二步：发送报文
            //第三步：接收报文（应答格式与 01 相同：从站地址+02+字节数+数据+CRC）
            OperateResult<byte[]> result = SendAndReceive(sendCommand.ToArray());

            int byteLength = length % 8 == 0 ? length / 8 : length / 8 + 1;

            if (result.IsSuccess)
            {
                //第四步：验证报文
                if (result.Content.Length == 5 + byteLength && CheckCRC(result.Content))
                {
                    //第五步：解析报文（同 01：跳 3 取数据段，字节转布尔数组再截取 length 个）
                    byte[] data = result.Content.Skip(3).Take(byteLength).ToArray();

                    return OperateResult.CreateSuccessResult(BitLib.GetBitArrayFromByteArray(data).Take(length).ToArray());
                }
                else
                {
                    return OperateResult.CreateFailResult<bool[]>("返回报文错误: " + BitConverter.ToString(result.Content));
                }
            }
            else
            {
                return OperateResult.CreateFailResult<bool[]>(result);
            }
        }

        /// <summary>
        /// 03 读保持型寄存器（4 区，可读可写）（出自 3.5）
        /// 做法：把上面的 ReadCoils 整段复制过来。五步骨架一步没动，只改"和寄存器有关"的四处（改动1~改动4）。
        /// </summary>
        public OperateResult<byte[]> ReadHoldingRegisters(ushort start, ushort length, byte slaveId = 1)
        {
            //改动1：注释里的"线圈"换成"寄存器"（纯说明文字，不影响运行）
            //发送报文格式（第 2 章 2.4 抓过的那条）：
            //从站地址 + 功能码 + 起始寄存器地址 + 寄存器数量 + CRC
            //例：03        03         00 05            00 02       D5 E8（读 3 号从站从 5 开始的 2 个寄存器）

            //第一步：拼接报文——和 ReadCoils 逐行相同
            List<byte> sendCommand = new List<byte>();
            sendCommand.Add(slaveId);                       //字节1：从站地址
            sendCommand.Add(0x03);                          //改动2：功能码 03 = 读保持型寄存器（4 区）
            sendCommand.Add((byte)(start / 256));           //字节3：起始地址高字节
            sendCommand.Add((byte)(start % 256));           //字节4：起始地址低字节
            sendCommand.Add((byte)(length / 256));          //字节5：寄存器数量高字节
            sendCommand.Add((byte)(length % 256));          //字节6：寄存器数量低字节
            sendCommand.AddRange(CRC16(sendCommand.ToArray(), sendCommand.Count));  //字节7~8：CRC

            //第二步：发送报文
            //第三步：接收报文
            OperateResult<byte[]> result = SendAndReceive(sendCommand.ToArray());

            //改动3：寄存器每个占 2 字节（16 位），所以数据段长度 = 数量 × 2
            //例：length=2 → byteLength=4（应答 03 03 04 00 64 00 C8 99 BA 里的"04"就是它）
            //    线圈那套"÷8 向上取整"这里用不上——那是按位打包的规矩，寄存器是整个字节来的
            int byteLength = length*2;

            if (result.IsSuccess)
            {
                //第四步：验证报文——公式没变：固定 5 字节 + 数据 byteLength 字节，再加 CRC 校验
                //例：03 03 04 00 64 00 C8 99 BA 共 9 字节 = 5 + 4 ✓
                if (result.Content.Length == 5 + byteLength && CheckCRC(result.Content))
                {
                    //第五步：解析报文——跳过开头 3 字节（从站地址、功能码、字节数计数），取走 byteLength 字节数据
                    byte[] data = result.Content.Skip(3).Take(byteLength).ToArray();

                    //改动4：读寄存器要的就是原始字节——不用拆位、不用截取，直接把 data 装进成功结果返回
                    //data 里每 2 字节是 1 个寄存器的值（高位在前）：00 64 = 100，00 C8 = 200
                    return OperateResult.CreateSuccessResult(data);
                }
                else
                {
                    //改动4（续）：下面三处返回的尖括号必须和方法返回类型对上——方法返回 OperateResult<byte[]>，
                    //              这里就得是 <byte[]>（粘来的 <bool[]> 不改，编译报 CS0029）
                    return OperateResult.CreateFailResult<byte[]>("返回报文错误: " + BitConverter.ToString(result.Content));
                }
            }
            else
            {
                return OperateResult.CreateFailResult<byte[]>(result);
            }
        }

        /// <summary>
        /// 04 读输入寄存器（3 区，只读——传感器读数之类）（出自 3.5）
        /// 和 ReadHoldingRegisters 结构一模一样，只有功能码不同（改动2 那一行：0x04）。
        /// </summary>
        public OperateResult<byte[]> ReadInputRegisters(ushort start, ushort length, byte slaveId = 1)
        {
            //发送报文格式（第 2 章 2.5 抓过的那条）：
            //从站地址 + 功能码 + 起始寄存器地址 + 寄存器数量 + CRC
            //例：04        04         00 0A            00 05       10 5E（读 4 号从站从 10 开始的 5 个寄存器）

            //第一步：拼接报文
            List<byte> sendCommand = new List<byte>();
            sendCommand.Add(slaveId);                       //字节1：从站地址
            sendCommand.Add(0x04);                          //字节2：功能码 04 = 读输入寄存器（3 区）——与 03 唯一的实质区别
            sendCommand.Add((byte)(start / 256));           //字节3：起始地址高字节
            sendCommand.Add((byte)(start % 256));           //字节4：起始地址低字节
            sendCommand.Add((byte)(length / 256));          //字节5：寄存器数量高字节
            sendCommand.Add((byte)(length % 256));          //字节6：寄存器数量低字节
            sendCommand.AddRange(CRC16(sendCommand.ToArray(), sendCommand.Count));  //字节7~8：CRC

            //第二步：发送报文
            //第三步：接收报文
            OperateResult<byte[]> result = SendAndReceive(sendCommand.ToArray());

            //寄存器每个 2 字节：length=5 → byteLength=10（应答 04 04 0A 00 01 ... 00 05 36 EA 里的"0A"就是它）
            int byteLength = length * 2;

            if (result.IsSuccess)
            {
                //第四步：验证报文（例：04 04 0A + 10 字节数据 + 36 EA 共 15 字节 = 5 + 10 ✓）
                if (result.Content.Length == 5 + byteLength && CheckCRC(result.Content))
                {
                    //第五步：解析报文——跳 3 取数据段，直接返回（每 2 字节 1 个寄存器值，高位在前）
                    byte[] data = result.Content.Skip(3).Take(byteLength).ToArray();

                    return OperateResult.CreateSuccessResult(data);
                }
                else
                {
                    return OperateResult.CreateFailResult<byte[]>("返回报文错误: " + BitConverter.ToString(result.Content));
                }
            }
            else
            {
                return OperateResult.CreateFailResult<byte[]>(result);
            }
        }

        /// <summary>
        /// 0F 写多输出线圈（出自 3.8）——第一个"请求长度不固定、应答不照抄"的方法
        /// 请求：从站地址 + 0F + 起始地址(2) + 线圈数量(2) + 字节计数(1) + 数据(N) + CRC(2)，共 9 + N 字节
        /// 应答：从站地址 + 0F + 起始地址(2) + 线圈数量(2) + CRC(2)，固定 8 字节（不回传写入的内容）
        /// </summary>
        public OperateResult WriteMultipleCoils(ushort start, bool[] values, byte slaveId = 1)
        {
            //发送报文格式
            //从站地址+功能码+写入线圈地址+线圈数量+字节计数+写入数据+CRC

            //第一步：拼接报文

            //① 先把 bool[] 打包成字节：每 8 个线圈装 1 个字节，第 1 个线圈在 bit0（低位在前，和读线圈应答的规矩相同）
            //  例：8 个全 true → FF；10 个（1开1关交替）→ 55 01（第 2 个字节只有 2 个有效位）
            //  ⚠️ values 是 null 或空数组时，这个现成函数会直接抛异常（本方法没有入参检查，视频里也没写）
            byte[] wByteArray = ByteArrayLib.GetByteArrayFromBoolArray(values);

            List<byte> sendCommand = new List<byte>();
            sendCommand.Add(slaveId);                               //字节1：从站地址
            sendCommand.Add(0x0F);                                  //字节2：功能码 0F（= 15）写多输出线圈
            sendCommand.Add((byte)(start / 256));                   //字节3：起始地址高字节
            sendCommand.Add((byte)(start % 256));                   //字节4：起始地址低字节
            sendCommand.Add((byte)(values.Length / 256));           //字节5：线圈数量高字节（数量 = bool 数组的长度）
            sendCommand.Add((byte)(values.Length % 256));           //字节6：线圈数量低字节
            sendCommand.Add((byte)wByteArray.Length);               //字节7：字节计数 = 数据段的字节数（打包后有几个字节）
            sendCommand.AddRange(wByteArray);                       //字节8~：写入数据，N 字节
            sendCommand.AddRange(CRC16(sendCommand.ToArray(), sendCommand.Count));  //最后 2 字节：CRC

            //第二步：发送报文
            //第三步：接收报文
            OperateResult<byte[]> result = SendAndReceive(sendCommand.ToArray());

            if (result.IsSuccess)
            {
                //第四步：验证报文——0F 的应答固定 8 字节，所以这里直接写 8（05/06 用 sendCommand.Count 是因为应答照抄）
                if (result.Content.Length == 8 && CheckCRC(result.Content))
                {
                    //第五步：解析报文——应答不再是请求的照抄（请求 9+N 字节，应答 8 字节），只能比"相同的部分"：
                    //        前 6 字节 = 从站地址 + 功能码 + 起始地址 + 线圈数量，两边都有。Take(6) 各取前 6 个来比
                    //        （不比：字节计数、写入数据——应答里没有；CRC——长度不同必然不同，第四步已各验过）
                    if (ByteArrayLib.GetByteArrayEquals(sendCommand.Take(6).ToArray(), result.Content.Take(6).ToArray()))
                    {
                        return OperateResult.CreateSuccessResult();
                    }
                    else
                    {
                        //长度 8、CRC 对，但地址/数量对不上
                        return OperateResult.CreateFailResult("接收报文不正确: " + BitConverter.ToString(result.Content));
                    }
                }
                else
                {
                    //长度不是 8 或 CRC 不过（异常应答 01 8F ×× 只有 5 字节，也会落在这里）
                    return OperateResult.CreateFailResult("返回报文错误: " + BitConverter.ToString(result.Content));
                }
            }
            else
            {
                //通信本身没成：老师这里写的是 CreateFailResult(result.Message)——只把错误信息带出去，ErrorCode 没带
                //  （05/06 里是 new OperateResult(false, ErrorCode, Message) 两样都带；两种都能编译，这里照视频）
                return OperateResult.CreateFailResult(result.Message);
            }
        }

        /// <summary>
        /// 10 写多个寄存器（4 区）（出自 3.9）
        /// 做法：把 WriteMultipleCoils 整段复制。0F 和 10 的请求/应答形状完全相同（请求 9+N、应答固定 8 字节），
        /// 区别只在"数据怎么来"：寄存器数据本来就是整字节，不用打包。
        /// 请求：从站地址 + 10 + 起始地址(2) + 寄存器数量(2) + 字节计数(1) + 数据(N) + CRC(2)
        /// 应答：从站地址 + 10 + 起始地址(2) + 寄存器数量(2) + CRC(2)，固定 8 字节
        /// </summary>
        public OperateResult WriteMultipleRegisters(ushort start, byte[] values, byte slaveId = 1)
        {
            //入参检查：values 是要写进去的原始字节，每 2 字节 = 1 个寄存器，所以长度必须是 2 的倍数（且不能是空的）
            //  合格 → 往下走；不合格 → 直接失败，不发报文（写法同 3.7，null 必须先查）
            if (values == null || values.Length == 0 || values.Length % 2 != 0)
            {
                return OperateResult.CreateFailResult("写入字节数组长度必须是大于2的偶数");
            }

            //发送报文格式
            //从站地址+功能码+写入寄存器地址+寄存器数量+字节计数+写入数据+CRC

            //第一步：拼接报文（例：03 10 00 00 00 03 06 00 64 00 64 00 64 D0 3E，把 3 号从站从 0 开始的 3 个寄存器都写成 100）
            List<byte> sendCommand = new List<byte>();
            sendCommand.Add(slaveId);                               //字节1：从站地址
            sendCommand.Add(0x10);                                  //字节2：功能码 10（= 十进制 16）写多个寄存器
            sendCommand.Add((byte)(start / 256));                   //字节3：起始地址高字节
            sendCommand.Add((byte)(start % 256));                   //字节4：起始地址低字节
            sendCommand.Add((byte)(values.Length / 2 / 256));       //字节5：寄存器数量高字节——⚠️ 是"字节数 ÷ 2"，不是字节数
            sendCommand.Add((byte)(values.Length / 2 % 256));       //字节6：寄存器数量低字节（例：6 字节 = 3 个寄存器 → 00 03）
            sendCommand.Add((byte)values.Length);                   //字节7：字节计数 = 数据段的字节数，就是 values 的长度
            sendCommand.AddRange(values);                           //字节8~：写入数据，每 2 字节 1 个寄存器值（高位在前）
            sendCommand.AddRange(CRC16(sendCommand.ToArray(), sendCommand.Count));  //最后 2 字节：CRC

            //第二步：发送报文
            //第三步：接收报文
            OperateResult<byte[]> result = SendAndReceive(sendCommand.ToArray());

            // ↓ 从这里到方法结尾，和 3.8 的 WriteMultipleCoils 逐行相同
            if (result.IsSuccess)
            {
                //第四步：验证报文——10 的应答也是固定 8 字节
                if (result.Content.Length == 8 && CheckCRC(result.Content))
                {
                    //第五步：解析报文——前 6 字节（从站地址、功能码、起始地址、寄存器数量）两边相同，取出来比
                    if (ByteArrayLib.GetByteArrayEquals(sendCommand.Take(6).ToArray(), result.Content.Take(6).ToArray()))
                    {
                        return OperateResult.CreateSuccessResult();
                    }
                    else
                    {
                        return OperateResult.CreateFailResult("接收报文不正确: " + BitConverter.ToString(result.Content));
                    }
                }
                else
                {
                    //长度不是 8 或 CRC 不过（异常应答 03 90 ×× 只有 5 字节，也会落在这里）
                    return OperateResult.CreateFailResult("返回报文错误: " + BitConverter.ToString(result.Content));
                }
            }
            else
            {
                return OperateResult.CreateFailResult(result.Message);
            }
        }

        /// <summary>
        /// 05 写单输出线圈（出自 3.6）
        /// 五步骨架同读方法，但这节老师是手敲 + 逐行粘贴（不是 3.5 那样整段复制），后三步有两处新东西：
        /// ① bool 参数怎么变成报文里的 2 个字节（FF 00 / 00 00）
        /// ② 写方法的应答 = 请求原样照抄，所以第五步是"逐字节比对应答和请求"，不是挖数据
        /// </summary>
        public OperateResult WriteSingleCoil(ushort start, bool value, byte slaveId = 1)
        {
            //发送报文格式（第 2 章 2.6 抓过的那条）：
            //从站地址 + 功能码 + 写入线圈地址 + 写入值 + CRC
            //例：01        05       00 01          FF 00    DD FA（把 1 号从站的线圈 1 置为开）

            //第一步：拼接报文——固定 8 字节
            List<byte> sendCommand = new List<byte>();
            sendCommand.Add(slaveId);                       //字节1：从站地址
            sendCommand.Add(0x05);                          //字节2：功能码 05 = 写单输出线圈
            sendCommand.Add((byte)(start / 256));           //字节3：线圈地址高字节
            sendCommand.Add((byte)(start % 256));           //字节4：线圈地址低字节
            //True 0xFF 0x00  False 0x00 0x00
            //字节5：写入值高字节——value 是 bool（true/false），报文里约定 FF=开、00=关，所以这里要"翻译"一次：
            //       三目运算符： 条件 ? 成立时的值 : 不成立时的值。0xFF 这种整数写法 C# 默认当 int，
            //       必须 (byte) 强转才放得进 List<byte>；两个分支类型要一致，所以两边都转（老师视频里也是这么写的）
            sendCommand.Add(value ? (byte)0xFF : (byte)0x00);
            sendCommand.Add(0x00);                          //字节6：写入值低字节，固定 00（FF 00 / 00 00 的后一半）
            sendCommand.AddRange(CRC16(sendCommand.ToArray(), sendCommand.Count));  //字节7~8：CRC

            //第二步：发送报文
            //第三步：接收报文
            OperateResult<byte[]> result = SendAndReceive(sendCommand.ToArray());

            if (result.IsSuccess)
            {
                //第四步：验证报文——和读方法比，"5 + byteLength"换成了 sendCommand.Count（= 8）
                //        因为 05 的应答长度不靠算，它就该和自己发出去的请求一样长
                if (result.Content.Length == sendCommand.Count && CheckCRC(result.Content))
                {
                    //第五步：解析报文——写方法没有数据可挖，改查一件事：应答是不是请求的原样照抄
                    //GetByteArrayEquals：两个数组长度相同且逐字节相同才返回 true（DataConvertLib 现成的）
                    if (ByteArrayLib.GetByteArrayEquals(sendCommand.ToArray(), result.Content))
                    {
                        //不带尖括号的 CreateSuccessResult()：只表示"成了"，不带数据（方法返回 OperateResult，没有 <T>）
                        return OperateResult.CreateSuccessResult();
                    }
                    else
                    {
                        //长度对、CRC 对，但内容不是照抄（比如从站回的地址或值不对）
                        return OperateResult.CreateFailResult("发送报文与接收报文不一致");
                    }
                }
                else
                {
                    //长度不对或 CRC 不过（异常应答 01 85 ×× 只有 5 字节，也会落在这里）
                    return OperateResult.CreateFailResult("返回报文错误: " + BitConverter.ToString(result.Content));
                }
            }
            else
            {
                //⚠️ 视频笔误（3.6 结尾，约 5 分 56 秒画面里 result 下面有红波浪线，到视频结束没改）：
                //   老师写的是 return OperateResult.CreateFailResult(result); ——编译不过（CS1503）。
                //   原因：不带尖括号的 CreateFailResult 只有两种写法——() 和 ("错误文字")；"把一个失败结果原样搬过来"
                //   的重载只存在于带尖括号的版本（3.4~3.5 用的 CreateFailResult<bool[]>(result)）。
                //   这里改成手写 new，三样东西和那个重载内部的做法逐项相同：成没成=false、错误码、错误信息
                return new OperateResult(false, result.ErrorCode, result.Message);
            }
        }

        /// <summary>
        /// 06 写单寄存器（4 区）（出自 3.7）
        /// 做法：把 WriteSingleCoil 整段复制，删掉 bool→FF 00 那两行换成 AddRange(value)，功能码改 0x06。
        /// 多了一样读方法和 05 都没有的东西：方法开头先查入参（value 必须正好 2 字节）。
        /// </summary>
        public OperateResult WriteSingleRegister(ushort start, byte[] value, byte slaveId = 1)
        {
            //第零步：入参检查（3.7 新增）——一个寄存器 = 2 字节，value 不是 2 字节就拼不出合法报文，直接失败，不发任何东西
            //        顺序有讲究：value == null 要写在前面。value 是 null 时访问 value.Length 会直接抛异常
            if (value == null || value.Length != 2)
            {
                return OperateResult.CreateFailResult("写入字节数组长度必须为2");
            }

            //发送报文格式（第 2 章 2.7 抓过的那条）：
            //从站地址 + 功能码 + 写入寄存器地址 + 写入值 + CRC
            //例：03        06       00 05            00 C8    99 BF（把 3 号从站的寄存器 5 写成 200）

            //第一步：拼接报文——固定 8 字节
            List<byte> sendCommand = new List<byte>();
            sendCommand.Add(slaveId);                       //字节1：从站地址
            sendCommand.Add(0x06);                          //字节2：功能码 06 = 写单寄存器
            sendCommand.Add((byte)(start / 256));           //字节3：寄存器地址高字节
            sendCommand.Add((byte)(start % 256));           //字节4：寄存器地址低字节
            //字节5~6：写入值。和 05 不同，这里不需要翻译——调用方给的就是 2 个字节（高位在前，200 → 00 C8），
            //         AddRange 把整个数组的元素按顺序逐个追加（Add 一次只能加 1 个，AddRange 一次加一组）
            sendCommand.AddRange(value);
            sendCommand.AddRange(CRC16(sendCommand.ToArray(), sendCommand.Count));  //字节7~8：CRC

            //第二步：发送报文
            //第三步：接收报文
            OperateResult<byte[]> result = SendAndReceive(sendCommand.ToArray());

            if (result.IsSuccess)
            {
                //第四步：验证报文——长度 = 请求长度（8），再加 CRC（和 05 完全一样）
                if (result.Content.Length == sendCommand.Count && CheckCRC(result.Content))
                {
                    //第五步：解析报文——06 的应答也是"请求照抄"，逐字节比对（和 05 完全一样）
                    if (ByteArrayLib.GetByteArrayEquals(sendCommand.ToArray(), result.Content))
                    {
                        return OperateResult.CreateSuccessResult();
                    }
                    else
                    {
                        return OperateResult.CreateFailResult("发送报文与接收报文不一致");
                    }
                }
                else
                {
                    //长度不对或 CRC 不过（异常应答 03 86 ×× 只有 5 字节，也会落在这里）
                    return OperateResult.CreateFailResult("返回报文错误: " + BitConverter.ToString(result.Content));
                }
            }
            else
            {
                //通信本身没成：写法同 3.6（3.6 视频里的 CreateFailResult(result) 编译不过，原因见那里的 ⚠️ 注释）
                return new OperateResult(false, result.ErrorCode, result.Message);
            }
        }

        #region  CRC校验
        //↓ 整段从课程资料【03】相关代码\CRC.txt 拷进来（老师视频里也是这么做的）。
        //  查表法算 CRC16：两个 256 项的表 + 逐字节"异或→查表"。
        //  它是纯工具函数，现在只需知道：算出来的 CRC 和第 2 章手算/抓包验证过的完全一致
        //  （例：01 01 00 00 00 0A → BC 0D）。返回的 {res[0], res[1]} 就是线上传输顺序（低位在前）。

        //⚠️ 两个表共 512 项，一个都不能错（错 1 项 = 某些报文会被误判成 CRC 不过）。3.4 时手抄错过 12 项，
        //   已用脚本与资料 CRC.txt 逐项比对改正（2026-12-12）。以后要动这里，先和 CRC.txt 比对。
        private readonly byte[] aucCRCHi = {
             0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41,
             0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40,
             0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41,
             0x00, 0xC1, 0x81, 0x40, 0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41,
             0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41,
             0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40,
             0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40,
             0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40,
             0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41,
             0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40,
             0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41,
             0x00, 0xC1, 0x81, 0x40, 0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41,
             0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41,
             0x00, 0xC1, 0x81, 0x40, 0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41,
             0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41,
             0x00, 0xC1, 0x81, 0x40, 0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41,
             0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41,
             0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x00, 0xC1, 0x81, 0x40,
             0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41,
             0x00, 0xC1, 0x81, 0x40, 0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41,
             0x00, 0xC1, 0x81, 0x40, 0x01, 0xC0, 0x80, 0x41, 0x01, 0xC0, 0x80, 0x41,
             0x00, 0xC1, 0x81, 0x40
         };
        private readonly byte[] aucCRCLo = {
             0x00, 0xC0, 0xC1, 0x01, 0xC3, 0x03, 0x02, 0xC2, 0xC6, 0x06, 0x07, 0xC7,
             0x05, 0xC5, 0xC4, 0x04, 0xCC, 0x0C, 0x0D, 0xCD, 0x0F, 0xCF, 0xCE, 0x0E,
             0x0A, 0xCA, 0xCB, 0x0B, 0xC9, 0x09, 0x08, 0xC8, 0xD8, 0x18, 0x19, 0xD9,
             0x1B, 0xDB, 0xDA, 0x1A, 0x1E, 0xDE, 0xDF, 0x1F, 0xDD, 0x1D, 0x1C, 0xDC,
             0x14, 0xD4, 0xD5, 0x15, 0xD7, 0x17, 0x16, 0xD6, 0xD2, 0x12, 0x13, 0xD3,
             0x11, 0xD1, 0xD0, 0x10, 0xF0, 0x30, 0x31, 0xF1, 0x33, 0xF3, 0xF2, 0x32,
             0x36, 0xF6, 0xF7, 0x37, 0xF5, 0x35, 0x34, 0xF4, 0x3C, 0xFC, 0xFD, 0x3D,
             0xFF, 0x3F, 0x3E, 0xFE, 0xFA, 0x3A, 0x3B, 0xFB, 0x39, 0xF9, 0xF8, 0x38,
             0x28, 0xE8, 0xE9, 0x29, 0xEB, 0x2B, 0x2A, 0xEA, 0xEE, 0x2E, 0x2F, 0xEF,
             0x2D, 0xED, 0xEC, 0x2C, 0xE4, 0x24, 0x25, 0xE5, 0x27, 0xE7, 0xE6, 0x26,
             0x22, 0xE2, 0xE3, 0x23, 0xE1, 0x21, 0x20, 0xE0, 0xA0, 0x60, 0x61, 0xA1,
             0x63, 0xA3, 0xA2, 0x62, 0x66, 0xA6, 0xA7, 0x67, 0xA5, 0x65, 0x64, 0xA4,
             0x6C, 0xAC, 0xAD, 0x6D, 0xAF, 0x6F, 0x6E, 0xAE, 0xAA, 0x6A, 0x6B, 0xAB,
             0x69, 0xA9, 0xA8, 0x68, 0x78, 0xB8, 0xB9, 0x79, 0xBB, 0x7B, 0x7A, 0xBA,
             0xBE, 0x7E, 0x7F, 0xBF, 0x7D, 0xBD, 0xBC, 0x7C, 0xB4, 0x74, 0x75, 0xB5,
             0x77, 0xB7, 0xB6, 0x76, 0x72, 0xB2, 0xB3, 0x73, 0xB1, 0x71, 0x70, 0xB0,
             0x50, 0x90, 0x91, 0x51, 0x93, 0x53, 0x52, 0x92, 0x96, 0x56, 0x57, 0x97,
             0x55, 0x95, 0x94, 0x54, 0x9C, 0x5C, 0x5D, 0x9D, 0x5F, 0x9F, 0x9E, 0x5E,
             0x5A, 0x9A, 0x9B, 0x5B, 0x99, 0x59, 0x58, 0x98, 0x88, 0x48, 0x49, 0x89,
             0x4B, 0x8B, 0x8A, 0x4A, 0x4E, 0x8E, 0x8F, 0x4F, 0x8D, 0x4D, 0x4C, 0x8C,
             0x44, 0x84, 0x85, 0x45, 0x87, 0x47, 0x46, 0x86, 0x82, 0x42, 0x43, 0x83,
             0x41, 0x81, 0x80, 0x40
         };

        //对 data 前 length 个字节算 CRC16，返回两个字节（res[0] 先发 = 低字节，res[1] 后发 = 高字节）
        private byte[] CRC16(byte[] data, int length)
        {
            int i = 0;
            byte[] res = new byte[2] { 0xFF, 0xFF };
            ushort iIndex;
            while (length-- > 0)
            {
                iIndex = (ushort)(res[0] ^ data[i++]);
                res[0] = (byte)(res[1] ^ aucCRCHi[iIndex]);
                res[1] = aucCRCLo[iIndex];
            }
            return res;
        }

        //校验收到的报文：取前(长度-2)字节重新算 CRC，和报文最后两个字节比，一致才算过
        private bool CheckCRC(byte[] value)
        {
            if (value == null) return false;
            if (value.Length <= 2) return false;
            byte[] buf = value.Take(value.Length - 2).ToArray();        //报文本体（去掉末尾 CRC 2 字节）
            byte[] crc1 = value.Skip(value.Length - 2).ToArray();       //报文里带来的 CRC
            byte[] crc2 = CRC16(buf, buf.Length);                       //自己重算的 CRC

            return BitConverter.ToString(crc1) == BitConverter.ToString(crc2);
        }

        #endregion

        /// <summary>
        /// 写寄存器里的某一位：先读出寄存器，改掉指定的那一位，再写回去
        /// </summary>
        // =====================================================================================
        // 例：1 号从站的寄存器 5 现在的值是 12 34，调用 WriteRegisterBit("5.3", true)，把第 3 位写成 1。
        //     这个方法一共发两条报文：先读出寄存器现在的值，改好那一位，再写回去。
        //
        // ① 第一条：读寄存器 5 现在的值（发 8 字节）
        //     01      从站地址，就是参数 slaveId
        //     03      功能码：读寄存器
        //     00 05   要读的是 5 号寄存器，就是 address 里点号前面的 "5"
        //     00 01   要读的寄存器个数：1 个。只读 5 号寄存器这一个
        //     94 0B   CRC 校验
        //
        //    从站回 7 字节：01 03 02 12 34 B5 33
        //     01      从站地址
        //     03      功能码
        //     02      后面的数据有 2 个字节
        //     12 34   寄存器 5 现在的值，代码里就是 rResult.Content
        //     B5 33   CRC 校验
        //
        // ② 改寄存器 5 的值 12 34 的第 3 位（isLittleEndian 用默认的 true）。
        //    读的报文（功能码 03）：01 03 02 [12 34] B5 33，12 34 是从站告诉主站的、寄存器 5 现在的值
        //    写的报文（功能码 06）：01 06 00 05 [12 3C] 95 7A，12 3C 是主站要写进寄存器 5 的值
        //    寄存器 5 的值是 16 位，从最右边开始编号，第 0 位到第 15 位：
        //             1    2    3    4
        //          0001 0010 0011 0100
        //    第 0~7 位在第 2 个字节 34 里，第 8~15 位在第 1 个字节 12 里，所以第 3 位在 34 里，只改 34，12 不动。
        //     34 = 0011 0100，从右往左数，第 3 位是 0
        //          改成 1 之后
        //     3C = 0011 1100
        //    改完的值是 12 3C，代码里就是 wData
        //
        // ③ 第二条：把改好的值写回寄存器 5（发 8 字节）
        //     01      从站地址
        //     06      功能码：写 1 个寄存器
        //     00 05   要写的是 5 号寄存器
        //     12 3C   要写入的值，就是 wData
        //     95 7A   CRC 校验
        //
        //    从站原样返回这一条：01 06 00 05 12 3C 95 7A，方法返回成功。
        //    寄存器 5 的值从 12 34（4660）变成 12 3C（4676）。
        // =====================================================================================
        /// <param name="address">寄存器号和位序号，如 "5.3"：5 是寄存器号（读报文里的 00 05），3 是位序号（位序号是 0~15）</param>
        /// <param name="value">这一位写成 1（true）还是 0（false），上例的 true 把 34 变成了 3C</param>
        /// <param name="isLittleEndian">true（默认）：位序号 0~7 在第 2 个字节（上例改的是 34），8~15 在第 1 个字节，Modbus 标准用这种；false：相反，0~7 在第 1 个字节。参数名的意思和实际效果是反的，拿不准就用默认的 true</param>
        /// <param name="slaveId">从站地址，就是上面报文的第 1 个字节 01</param>
        public OperateResult WriteRegisterBit(string address, bool value, bool isLittleEndian = true, byte slaveId = 1)
        {
            //address的格式必须是0.10

            // 地址里要有一个且只有一个 "."
            if (address.Contains(".") && address.Split('.').Length == 2)
            {
                // 按 "." 把 address 拆成点号前、点号后两段："5.3" 拆成 info[0] = "5"、info[1] = "3"
                string[] info = address.Split('.');

                // 把 address 里点号前后的两段文字变成数字："5.3" 的点号前面是 "5"，变成 start = 5（寄存器号，写进报文里就是 00 05），
                // 点号后面是 "3"，变成 index = 3（位序号）
                // 有一段变不成数字（比如 "a.3" 的点号前面 "a"），走下面的 else，返回失败
                if (ushort.TryParse(info[0], out ushort start) && ushort.TryParse(info[1], out ushort index))
                {
                    // 位序号要在 0~15
                    if (index >= 0 && index <= 15)
                    {
                        // 读寄存器 5 的当前值：发 01 03 00 05 00 01 94 0B，收 01 03 02 12 34 B5 33
                        var rResult = this.ReadHoldingRegisters(start, 1, slaveId);
                        if (rResult.IsSuccess)
                        {
                            // 改寄存器 5 的第 3 位：index = 3 在第 2 个字节，12 34 变成 12 3C
                            byte[] wData = rResult.Content;
                            if (isLittleEndian)
                            {
                                int byteIndex = index < 8 ? 1 : 0;
                                wData[byteIndex] = ByteLib.SetbitValue(wData[byteIndex], index % 8, value);
                            }
                            else
                            {
                                int byteIndex = index < 8 ? 0 : 1;
                                wData[byteIndex] = ByteLib.SetbitValue(wData[byteIndex], index % 8, value);
                            }

                            // 写回去：发 01 06 00 05 12 3C 95 7A
                            return this.WriteSingleRegister(start, wData, slaveId);
                        }
                        else
                        {
                            // 没读到寄存器 5，返回读的结果，不写
                            return rResult;
                        }
                    }
                    else
                    {
                        return OperateResult.CreateFailResult("位偏移索引必须在0-15之间");
                    }
                }
                else
                {
                    return OperateResult.CreateFailResult("地址格式X.Y必须是有效的整数");
                }
            }
            else
            {
                return OperateResult.CreateFailResult("地址格式必须为X.Y");
            }
        }
    }
}
