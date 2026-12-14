using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using xbd.DataConvertLib;

namespace xbd.ModbusLib
{
    //功能码枚举：8 个功能码起名字，代码里写 FunctionCode.ReadCoils 比 0x01 好认
    //值就是报文里功能码那 1 个字节的值（第 2 章抓过的 01/02/03/04/05/06/0F/10）
    public enum FunctionCode
    {
        ReadCoils = 0x01,              //01 读输出线圈（0x 区，可读可写）
        ReadInputs = 0x02,             //02 读输入线圈（1x 区，只读）
        ReadHoldingRegisters = 0x03,   //03 读保持型寄存器（4x 区，可读可写——和 04 的区是反的，别记混）
        ReadInputRegisters = 0x04,     //04 读输入寄存器（3x 区，只读）
        WriteSingleCoil = 0x05,        //05 写单个输出线圈（0x 区）
        WriteSingleRegister = 0x06,    //06 写单个寄存器（4x 区）
        WriteMultipleCoils = 0x0F,     //0F 写多个输出线圈（0x 区）
        WriteMultipleRegisters = 0x10, //10 写多个寄存器（4x 区）
    }

    //TCP 通信类：继承 TCPBase（白得 Connect/DisConnect/SendAndReceive），实现 IModbusRW（承诺写满 8 个方法）
    //和 ModbusRTU 的差别：这一章改用"封装式"写法——拼接、验证、解析各抽成一个 private 通用方法，
    //8 个功能码方法只负责"拼→发收→验→析"五步串联，重复代码比 RTU 版少一大截。
    //7.3~7.9 填完 4 个读方法 + 05/06/0F/10 四个写方法 + WriteRegisterBit（写位，非接口功能码），9 个方法全部就位。
    public class ModbusTCP : TCPBase, IModbusRW
    {
        //默认的单元标识符：TCP 报文里叫"单元标识符"，作用和 RTU 的从站地址一样。
        //TCP 能把它做成属性存默认值，是因为报文里它是独立字节，调用方不传就用这个
        public byte SlaveId { get; set; } = 0x01;

        #region 读取输出线圈

        /// <summary>
        /// 01 读输出线圈（出自 7.3）——不带从站地址的重载：用 SlaveId 属性里的默认值
        /// </summary>
        public OperateResult<bool[]> ReadCoils(ushort start, ushort length)
        {
            return ReadCoils(start, length, SlaveId);
        }

        /// <summary>
        /// 01 读输出线圈（出自 7.3）——第一个真方法，五步串联
        /// 五步：拼接报文 → 发送 → 接收 → 验证报文 → 解析报文
        /// </summary>
        public OperateResult<bool[]> ReadCoils(ushort start, ushort length, byte slaveId = 1)
        {
            //第一步：拼接报文
            //参数依次:起始地址/线圈数量/从站地址/功能码；返回值=拼好的 12 字节请求报文
            byte[] sendCommand = BuildReadMessageFrame(start, length, slaveId, FunctionCode.ReadCoils);

            //第二步：发送报文
            //第三步：接收报文——发送和接收都在 7.2 的 SendAndReceive 里，一步到位
            var result = SendAndReceive(sendCommand);   //result = 发收管道的最终结果：IsSuccess 成没成 / Message 错误话 / Content 收到的应答字节

            if (result.IsSuccess)
            {
                //第四步：验证报文
                //参数依次:返回的报文/从站地址/是读报文/数据段字节数——线圈按位打包，字节数交给库函数算
                var receive = CheckResponse(result.Content, slaveId, true, UShortLib.GetByteLengthFromBoolLength(length));   //receive = 验证结果：IsSuccess 过没过 / Message 失败原因（验证不带数据，没 Content）

                if (receive.IsSuccess)
                {
                    //第五步：解析报文数据段
                    //isBit 传 true：线圈按位解析；返回的 OperateResult 不会失败，直接取 Content
                    byte[] data = AnalysisResponseMessage(result.Content, true).Content;   //data = 应答里的数据段字节（截取前的全量，线圈按位转成了 0x01/0x00）

                    //每个字节 0x01=true 0x00=false → bool 数组；最后截取 length 个——
                    //解析方法不知道要几个线圈（10 个线圈占 2 字节=16 位，多余的位不要）
                    return OperateResult.CreateSuccessResult<bool[]>(data.Select(c => c == 0x01).Take(length).ToArray());
                }
                else
                {
                    //验证没过：把整个失败结果搬过去（重载会把错误码和错误信息一起带走）
                    return OperateResult.CreateFailResult<bool[]>(receive);
                }
            }
            else
            {
                //发送接收本身没成（比如"请求超时"）：只搬错误信息
                return OperateResult.CreateFailResult<bool[]>(result.Message);
            }
        }

        #endregion 读取输出线圈

        #region 读取输入线圈

        /// <summary>
        /// 02 读输入线圈（出自 7.3）——不带从站地址的重载：用 SlaveId 属性里的默认值
        /// </summary>
        public OperateResult<bool[]> ReadInputs(ushort start, ushort length)
        {
            return ReadInputs(start, length, SlaveId);
        }

        /// <summary>
        /// 02 读输入线圈（出自 7.3）——和 ReadCoils 逐行相同，唯一实质区别：功能码换成 FunctionCode.ReadInputs
        /// </summary>
        public OperateResult<bool[]> ReadInputs(ushort start, ushort length, byte slaveId = 1)
        {
            //第一步：拼接报文
            //参数依次:起始地址/线圈数量/从站地址/功能码
            byte[] sendCommand = BuildReadMessageFrame(start, length, slaveId, FunctionCode.ReadInputs);

            //第二步：发送报文
            //第三步：接收报文
            var result = SendAndReceive(sendCommand);   //result = 发收管道的最终结果：IsSuccess 成没成 / Message 错误话 / Content 收到的应答字节

            if (result.IsSuccess)
            {
                //第四步：验证报文
                //参数依次:返回的报文/从站地址/是读报文/数据段字节数
                var receive = CheckResponse(result.Content, slaveId, true, UShortLib.GetByteLengthFromBoolLength(length));   //receive = 验证结果：IsSuccess 过没过 / Message 失败原因（验证不带数据，没 Content）

                if (receive.IsSuccess)
                {
                    //第五步：解析报文数据段（输入线圈和输出线圈的应答格式相同，同样按位解析）
                    byte[] data = AnalysisResponseMessage(result.Content, true).Content;   //data = 应答里的数据段字节（截取前的全量，线圈按位转成了 0x01/0x00）

                    return OperateResult.CreateSuccessResult<bool[]>(data.Select(c => c == 0x01).Take(length).ToArray());
                }
                else
                {
                    return OperateResult.CreateFailResult<bool[]>(receive);
                }
            }
            else
            {
                return OperateResult.CreateFailResult<bool[]>(result.Message);
            }
        }

        #endregion 读取输入线圈

        #region 读取保持型寄存器

        /// <summary>
        /// 03 读保持型寄存器（出自 7.4）——不带从站地址的重载：用 SlaveId 属性里的默认值
        /// </summary>
        public OperateResult<byte[]> ReadHoldingRegisters(ushort start, ushort length)
        {
            return ReadHoldingRegisters(start, length, SlaveId);
        }

        /// <summary>
        /// 03 读保持型寄存器（出自 7.4）——和 ReadCoils 同构，只改四处：功能码 / 字节数公式 ×2 / 返回类型 byte[] / 解析不截取
        /// </summary>
        public OperateResult<byte[]> ReadHoldingRegisters(ushort start, ushort length, byte slaveId = 1)
        {
            //第一步：拼接报文
            //参数依次:起始地址/寄存器数量/从站地址/功能码
            byte[] sendCommand = BuildReadMessageFrame(start, length, slaveId, FunctionCode.ReadHoldingRegisters);

            //第二步：发送报文
            //第三步：接收报文
            var result = SendAndReceive(sendCommand);   //result = 发收管道的最终结果：IsSuccess 成没成 / Message 错误话 / Content 收到的应答字节

            if (result.IsSuccess)
            {
                //第四步：验证报文
                //参数依次:返回的报文/从站地址/是读报文/数据段字节数——寄存器每个占 2 字节，字节数 = length * 2（线圈的 ÷8 取整换成了 ×2）
                var receive = CheckResponse(result.Content, slaveId, true, (ushort)(length * 2));   //receive = 验证结果：IsSuccess 过没过 / Message 失败原因（验证不带数据，没 Content）

                if (receive.IsSuccess)
                {
                    //第五步：解析报文数据段
                    //⚠️ 老师最终版这里传 true（按位拆）——寄存器本应传 false（原始字节直接交出）；
                    //7.4 口述"现在的代码可能还有一些问题，测试的时候才能看出来"，工程跟最终版照抄，8.x 测试课验证修正
                    byte[] data = AnalysisResponseMessage(result.Content, true).Content;   //data = 应答里的数据段字节

                    //寄存器不用截取：读几个就是几对（每对 2 字节），整段直接交出去
                    return OperateResult.CreateSuccessResult<byte[]>(data);
                }
                else
                {
                    //验证没过：把整个失败结果搬过去（重载会把错误码和错误信息一起带走）
                    return OperateResult.CreateFailResult<byte[]>(receive);
                }
            }
            else
            {
                //发送接收本身没成（比如"请求超时"）：只搬错误信息
                return OperateResult.CreateFailResult<byte[]>(result.Message);
            }
        }

        #endregion 读取保持型寄存器

        #region 读取输入寄存器

        /// <summary>
        /// 04 读输入寄存器（出自 7.4）——不带从站地址的重载：用 SlaveId 属性里的默认值
        /// </summary>
        public OperateResult<byte[]> ReadInputRegisters(ushort start, ushort length)
        {
            return ReadInputRegisters(start, length, SlaveId);
        }

        /// <summary>
        /// 04 读输入寄存器（出自 7.4）——和 ReadHoldingRegisters 逐行相同，唯一实质区别：功能码换成 FunctionCode.ReadInputRegisters
        /// </summary>
        public OperateResult<byte[]> ReadInputRegisters(ushort start, ushort length, byte slaveId = 1)
        {
            //第一步：拼接报文
            //参数依次:起始地址/寄存器数量/从站地址/功能码
            byte[] sendCommand = BuildReadMessageFrame(start, length, slaveId, FunctionCode.ReadInputRegisters);

            //第二步：发送报文
            //第三步：接收报文
            var result = SendAndReceive(sendCommand);   //result = 发收管道的最终结果：IsSuccess 成没成 / Message 错误话 / Content 收到的应答字节

            if (result.IsSuccess)
            {
                //第四步：验证报文
                //参数依次:返回的报文/从站地址/是读报文/数据段字节数
                var receive = CheckResponse(result.Content, slaveId, true, (ushort)(length * 2));   //receive = 验证结果：IsSuccess 过没过 / Message 失败原因（验证不带数据，没 Content）

                if (receive.IsSuccess)
                {
                    //第五步：解析报文数据段（⚠️ 同 ReadHoldingRegisters：跟老师最终版传 true，8.x 测试课验证修正）
                    byte[] data = AnalysisResponseMessage(result.Content, true).Content;   //data = 应答里的数据段字节

                    return OperateResult.CreateSuccessResult<byte[]>(data);
                }
                else
                {
                    return OperateResult.CreateFailResult<byte[]>(receive);
                }
            }
            else
            {
                return OperateResult.CreateFailResult<byte[]>(result.Message);
            }
        }

        #endregion 读取输入寄存器

        #region 写入单输出线圈

        /// <summary>
        /// 05 写单个输出线圈（出自 7.5）——写方法的第一个：value=true 置位（FF 00）、false 复位（00 00）
        /// </summary>
        public OperateResult WriteSingleCoil(ushort start, bool value, byte slaveId = 1)
        {
            //第一步：拼接报文
            //参数依次:起始地址/写入值（bool 展开成暗号 FF 00 或 00 00）/从站地址/功能码；
            //最后的 coilLength 不用填——它只对 0F 写多线圈有用
            byte[] sendCommand = BuildWriteMessageFrame(start, value ? new byte[] { 0xFF, 0x00 } : new byte[] { 0x00, 0x00 }, slaveId, FunctionCode.WriteSingleCoil);   //sendCommand = 拼好的 12 字节请求报文

            //第二步：发送报文
            //第三步：接收报文
            var result = SendAndReceive(sendCommand);   //result = 发收管道的最终结果：IsSuccess 成没成 / Message 错误话 / Content 收到的应答字节

            if (result.IsSuccess)
            {
                //第四步：验证报文
                //isRead 传 false：写应答没有数据段，固定 12 字节；bytelength 不用填（写时用不上）
                var receive = CheckResponse(result.Content, slaveId, false);   //receive = 验证结果：IsSuccess 过没过 / Message 失败原因

                if (receive.IsSuccess)
                {
                    //第五步：比较发送与返回报文——写应答是请求的原样回显，不走解析器；
                    //逐字节全一致 = 从站确实执行了；有出入 = 报文在途中被动过或从站没执行
                    bool compare = ByteArrayLib.GetByteArrayEquals(result.Content, sendCommand);   //compare = 发送和返回的字节集是否完全相同

                    //三元运算符：compare 为 true 返回成功；否则失败，原因"发送与返回报文不一致"
                    return compare ? OperateResult.CreateSuccessResult() : OperateResult.CreateFailResult("发送与返回报文不一致");
                }
                else
                {
                    //验证没过：返回类型是非泛型 OperateResult（写方法只报成没成），只搬错误信息
                    return OperateResult.CreateFailResult(receive.Message);
                }
            }
            else
            {
                //发送接收本身没成（比如"请求超时"）：只搬错误信息
                return OperateResult.CreateFailResult(result.Message);
            }
        }

        #endregion 写入单输出线圈

        #region 写入单输出寄存器

        /// <summary>
        /// 06 写单个寄存器（出自 7.6）——和 WriteSingleCoil 走同一个拼接分支、同一套五步，两处不同：value 直传不展开暗号 + 开头多一道参数校验
        /// </summary>
        public OperateResult WriteSingleRegister(ushort start, byte[] value, byte slaveId = 1)
        {
            //参数校验：寄存器值 16 位，写多了写少了报文都不对——只认正好 2 个字节
            if (value == null || value.Length != 2)
            {
                return OperateResult.CreateFailResult("写入字节的长度必须是2");
            }

            //第一步：拼接报文
            //参数依次:起始地址/写入值（就是那 2 个字节，高位在前）/从站地址/功能码
            byte[] sendCommand = BuildWriteMessageFrame(start, value, slaveId, FunctionCode.WriteSingleRegister);   //sendCommand = 拼好的 12 字节请求报文

            //第二步：发送报文
            //第三步：接收报文
            var result = SendAndReceive(sendCommand);   //result = 发收管道的最终结果：IsSuccess 成没成 / Message 错误话 / Content 收到的应答字节

            if (result.IsSuccess)
            {
                //第四步：验证报文
                //isRead 传 false：写应答没有数据段，固定 12 字节（和 05 一样是原样回显）
                var receive = CheckResponse(result.Content, slaveId, false);   //receive = 验证结果：IsSuccess 过没过 / Message 失败原因

                if (receive.IsSuccess)
                {
                    //第五步：比较发送与返回报文——和 05 相同，回显逐字节一致才算成功
                    bool compare = ByteArrayLib.GetByteArrayEquals(result.Content, sendCommand);   //compare = 发送和返回的字节集是否完全相同

                    //三元运算符：compare 为 true 返回成功；否则失败，原因"发送与返回报文不一致"
                    return compare ? OperateResult.CreateSuccessResult() : OperateResult.CreateFailResult("发送与返回报文不一致");
                }
                else
                {
                    //验证没过：返回类型是非泛型 OperateResult（写方法只报成没成），只搬错误信息
                    return OperateResult.CreateFailResult(receive.Message);
                }
            }
            else
            {
                //发送接收本身没成（比如"请求超时"）：只搬错误信息
                return OperateResult.CreateFailResult(result.Message);
            }
        }

        #endregion 写入单输出寄存器

        #region 写入多个输出线圈

        /// <summary>
        /// 0F 写多个输出线圈（出自 7.7）——不带从站地址的重载：用 SlaveId 属性里的默认值
        /// </summary>
        public OperateResult WriteMultipleCoils(ushort start, bool[] values)
        {
            return WriteMultipleCoils(start, values, SlaveId);
        }

        /// <summary>
        /// 0F 写多个输出线圈（出自 7.7）——bool 数组由库打包成字节；0F 应答不是完整回显，第五步用"应答预演"来比较
        /// </summary>
        public OperateResult WriteMultipleCoils(ushort start, bool[] values, byte slaveId = 1)
        {
            //第一步：拼接报文
            //参数依次:起始地址/写入值（bool 数组交给库打包成字节，每 8 个线圈装 1 字节）/从站地址/功能码/线圈数量（0F 必须手填）
            byte[] sendCommand = BuildWriteMessageFrame(start,
                ByteArrayLib.GetByteArrayFromBoolArray(values), slaveId,
                FunctionCode.WriteMultipleCoils, (ushort)values.Length);   //sendCommand = 拼好的 14 字节请求报文（12 + 字节计数 1 + 数据 N）

            //第二步：发送报文
            //第三步：接收报文
            var result = SendAndReceive(sendCommand);   //result = 发收管道的最终结果：IsSuccess 成没成 / Message 错误话 / Content 收到的应答字节

            if (result.IsSuccess)
            {
                //第四步：验证报文
                //isRead 传 false：0F 应答固定 12 字节（和 05/06 一样，没有字节计数和数据段）
                var receive = CheckResponse(result.Content, slaveId, false);   //receive = 验证结果：IsSuccess 过没过 / Message 失败原因

                if (receive.IsSuccess)
                {
                    //第五步：比较发送与返回报文
                    //【前置知识】05/06 的应答是把请求原样抄回来；0F 不是——从站拿到数据执行完，应答里就不再带"字节计数 + 数据段"这两块
                    //所以 0F 的应答比请求短：请求 14 字节，应答只有 12 字节，长度字段也跟着从 0008 缩成了 0006
                    //这样拿整个请求和应答直接比必然对不上——照着应答的样子把请求裁一份（砍掉尾部、长度字段改成 0006），拿裁出来的去比
                    byte[] reqdata = sendCommand.Take(12).ToArray();   //reqdata = 请求的前 12 字节（Take 是 LINQ 取前 n 个，ToArray 落成数组）

                    reqdata[4] = 0x00;   //长度字段高字节：应答里恒为 0
                    reqdata[5] = 0x06;   //长度字段低字节：应答是 6（请求是 8）——预演要改的就是这个

                    bool compare = ByteArrayLib.GetByteArrayEquals(result.Content, reqdata);   //compare = 应答和预演是否逐字节相同

                    //三元运算符：compare 为 true 返回成功；否则失败——0F 的失败信息把收到的报文 hex 附上，方便排查
                    return compare ? OperateResult.CreateSuccessResult() : OperateResult.CreateFailResult("返回报文不正确，" + BitConverter.ToString(result.Content));
                }
                else
                {
                    //验证没过：返回类型是非泛型 OperateResult（写方法只报成没成），只搬错误信息
                    return OperateResult.CreateFailResult(receive.Message);
                }
            }
            else
            {
                //发送接收本身没成（比如"请求超时"）：只搬错误信息
                return OperateResult.CreateFailResult(result.Message);
            }
        }

        #endregion 写入多个输出线圈

        #region 写入多个输出寄存器

        /// <summary>
        /// 10 写多个寄存器（出自 7.8）——不带从站地址的重载：用 SlaveId 属性里的默认值
        /// </summary>
        public OperateResult WriteMultipleRegisters(ushort start, byte[] values)
        {
            return WriteMultipleRegisters(start, values, SlaveId);
        }

        /// <summary>
        /// 10 写多个寄存器（出自 7.8）——value 直接是拼好的字节（没有 0F 那步打包）；应答和 0F 同款不是完整回显，第五步用"应答预演"来比较
        /// </summary>
        public OperateResult WriteMultipleRegisters(ushort start, byte[] values, byte slaveId = 1)
        {
            //入参保险：寄存器值天生"每个 2 字节"，所以字节得成对——null/空、奇数字节都直接拦下
            if (values == null || values.Length == 0)
            {
                return OperateResult.CreateFailResult("写入字节数组不能为空");
            }

            if (values.Length % 2 != 0)
            {
                return OperateResult.CreateFailResult("写入字节数组必须为偶数");
            }

            //第一步：拼接报文
            //参数依次:起始地址/写入值（每个寄存器 2 字节，直接给拼好的字节）/从站地址/功能码
            //coilLength 不传（用默认值 0）：数量自动 = value.Length / 2，不用手填
            byte[] sendCommand = BuildWriteMessageFrame(start, values, slaveId, FunctionCode.WriteMultipleRegisters);   //sendCommand = 拼好的请求报文（12 + 字节计数 1 + 数据 N）

            //第二步：发送报文
            //第三步：接收报文
            var result = SendAndReceive(sendCommand);   //result = 发收管道的最终结果：IsSuccess 成没成 / Message 错误话 / Content 收到的应答字节

            if (result.IsSuccess)
            {
                //第四步：验证报文
                //isRead 传 false：10 应答固定 12 字节（和 05/06/0F 一样，没有字节计数和数据段）
                var receive = CheckResponse(result.Content, slaveId, false);   //receive = 验证结果：IsSuccess 过没过 / Message 失败原因

                if (receive.IsSuccess)
                {
                    //第五步：比较发送与返回报文
                    //【前置知识】和 0F 一个道理：10 的应答只回显请求的前 12 字节（单元标识符+功能码+起始+数量），长度字段固定 0006——
                    //拿请求的前 12 字节裁一份，把长度字段（下标 4~5）改成 00 06，造出"应答该长的样子"再逐字节比较
                    byte[] reqdata = sendCommand.Take(12).ToArray();   //reqdata = 请求的前 12 字节

                    reqdata[4] = 0x00;   //长度字段高字节：应答里恒为 0
                    reqdata[5] = 0x06;   //长度字段低字节：应答是 6（请求是 7 + 数据字节数，比应答大）——预演要改的就是这个

                    bool compare = ByteArrayLib.GetByteArrayEquals(result.Content, reqdata);   //compare = 应答和预演是否逐字节相同

                    //三元运算符：compare 为 true 返回成功；否则失败——失败信息把收到的报文 hex 附上
                    return compare ? OperateResult.CreateSuccessResult() : OperateResult.CreateFailResult("返回报文不正确，" + BitConverter.ToString(result.Content));
                }
                else
                {
                    //验证没过：返回类型是非泛型 OperateResult（写方法只报成没成），只搬错误信息
                    return OperateResult.CreateFailResult(receive.Message);
                }
            }
            else
            {
                //发送接收本身没成（比如"请求超时"）：只搬错误信息
                return OperateResult.CreateFailResult(result.Message);
            }
        }

        #endregion 写入多个输出寄存器

        #region 写入寄存器位方法

        /// <summary>
        /// 写寄存器里的某一位（出自 7.9，从 ModbusRTU 原样复制——两个类实现同一接口、方法名和参数完全一致，内部调用的
        /// ReadHoldingRegisters / WriteSingleRegister 在两边都存在，所以复制过来不用做任何处理）。
        /// 不在 IModbusRW 接口里，也不对应任何功能码：读（03）→ 改那一位 → 写（06），address 写成"寄存器.位"。
        /// </summary>
        // =====================================================================================
        // 例：1 号从站的寄存器 5 现在的值是 12 34，调用 WriteRegisterBit("5.3", true)，把第 3 位写成 1。
        //     这个方法一共发两条报文：先读出寄存器现在的值，改好那一位，再写回去。
        //
        // ① 第一条：读寄存器 5 现在的值（TCP 帧，无 CRC）
        //     00 01  事务标识符（第 1 次调用从 0001 起）
        //     00 00  协议类型，恒 0000
        //     00 06  长度字段：6（单元标识符之后共 6 字节）
        //     01     单元标识符，就是参数 slaveId
        //     03     功能码：读寄存器
        //     00 05  要读的是 5 号寄存器，就是 address 里点号前面的 "5"
        //     00 01  要读的寄存器个数：1 个
        //     ——整条：00 01 00 00 00 06 01 03 00 05 00 01（12 字节）
        //
        //    从站回：00 01 00 00 00 07 01 03 02 12 34（11 字节）
        //     00 07  长度字段：7
        //     02     后面的数据有 2 个字节
        //     12 34  寄存器 5 现在的值，代码里就是 rResult.Content
        //
        // ② 改寄存器 5 的值 12 34 的第 3 位（isLittleEndian 用默认的 true）。
        //    寄存器值是 16 位，从最右边开始编号，第 0 位到第 15 位：
        //             1    2    3    4
        //          0001 0010 0011 0100
        //    第 0~7 位在 34 里，第 8~15 位在 12 里，所以第 3 位在 34 里，只改 34，12 不动。
        //     34 = 0011 0100，从右往左数第 3 位是 0，改成 1 之后 3C = 0011 1100
        //    改完的值是 12 3C，代码里就是 wData
        //
        // ③ 第二条：把改好的值写回寄存器 5（06 报文）
        //     00 01 00 00 00 06 01 06 00 05 12 3C（12 字节），从站原样返回这一条，方法返回成功。
        //     寄存器 5 的值从 12 34（4660）变成 12 3C（4676）。
        // =====================================================================================
        // ⚠️ 跟最终版的连锁坑（和 7.4 的 ⚠️ 同源，8.x 测试课验证修正）：
        //   本方法指望 ReadHoldingRegisters 交回原始 2 字节（12 34），RTU 版确实是——但 TCP 版的 03 读按老师最终版
        //   传了 isBit=true（按位拆），1 个寄存器会交回 16 个"每位一个字节"。于是 wData 是 16 字节，最后
        //   WriteSingleRegister 的参数校验（长度必须是 2）必然拦下"写入字节的长度必须是2"。在 8.x 修正 7.4 的
        //   isBit 之前，这个方法在 TCP 类里到不了写那一步。
        /// <param name="address">寄存器号和位序号，如 "5.3"：5 是寄存器号（读报文里的 00 05），3 是位序号（0~15）</param>
        /// <param name="value">这一位写成 1（true）还是 0（false），上例的 true 把 34 变成了 3C</param>
        /// <param name="isLittleEndian">true（默认）：位序号 0~7 在第 2 个字节（上例改的是 34），8~15 在第 1 个字节，Modbus 标准用这种；false：相反，0~7 在第 1 个字节。参数名的意思和实际效果是反的，拿不准就用默认的 true</param>
        /// <param name="slaveId">从站地址，就是报文里的单元标识符</param>
        public OperateResult WriteRegisterBit(string address, bool value, bool isLittleEndian = true, byte slaveId = 1)
        {
            //address的格式必须是0.10

            //地址里要有一个且只有一个 "."（"0.10" 这种写法）
            if (address.Contains(".") && address.Split('.').Length == 2)
            {
                //按 "." 拆成两段："5.3" 拆成 info[0] = "5"（寄存器号）、info[1] = "3"（位序号）
                string[] info = address.Split('.');   //info = 点号前后两段文字

                //两段都要能变成数字（比如 "a.3" 的 "a" 变不成，走下面的 else 返回失败）
                if (ushort.TryParse(info[0], out ushort start) && ushort.TryParse(info[1], out ushort index))   //start = 寄存器号 / index = 位序号
                {
                    //位序号要在 0~15（一个寄存器就 16 位）
                    if (index >= 0 && index <= 15)
                    {
                        //先读取寄存器的值：发 00 01 00 00 00 06 01 03 00 05 00 01，收 …… 01 03 02 12 34
                        //参数依次:寄存器号（address 点号前的数）/读 1 个/从站地址
                        var rResult = this.ReadHoldingRegisters(start, 1, slaveId);   //rResult = 读结果：Content 是寄存器现在的值
                        if (rResult.IsSuccess)
                        {
                            //再做转换：改那一位
                            byte[] wData = rResult.Content;   //wData = 寄存器现在的值（打算改完拿去写回）

                            //两个字节谁装位 0~7，由 isLittleEndian 定：true 按 Modbus 标准（低字节在后），false 相反
                            //SetbitValue 参数依次:原字节/字节内的位号（index % 8）/这位写 1 还是 0
                            if (isLittleEndian)
                            {
                                int byteIndex = index < 8 ? 1 : 0;   //byteIndex = 该位所在的字节下标（位 0~7 → 第 2 个字节）
                                wData[byteIndex] = ByteLib.SetbitValue(wData[byteIndex], index % 8, value);
                            }
                            else
                            {
                                int byteIndex = index < 8 ? 0 : 1;   //byteIndex = 位 0~7 → 第 1 个字节（和 true 相反）
                                wData[byteIndex] = ByteLib.SetbitValue(wData[byteIndex], index % 8, value);
                            }

                            //最后写入：发 00 01 00 00 00 06 01 06 00 05 12 3C，06 的应答是回显，直接返回写的结果
                            //参数依次:寄存器号/改好的值/从站地址
                            return this.WriteSingleRegister(start, wData, slaveId);
                        }
                        else
                        {
                            //没读到寄存器，返回读的结果，不写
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

        #endregion 写入寄存器位方法

        //私有字段区：下面 3 个辅助成员只给本类的方法用
        //锁对象：TransactionId 每次取值都自增，多线程同时取会数乱，锁保证一次只让一个线程动它
        private static readonly object lockobj = new object();

        //事务标识符的当前值：从 0 起，属性每次取值先自增再返回，所以第一次拿到的是 1
        private ushort transactionId = 0;

        /// <summary>
        /// 事务处理标识符（出自 7.3）——只读属性：每次取值自增 1，到 65535 后回到 1
        /// 用途：请求里带上编号，应答会原样带回来，用来对"这个应答是哪条请求的"
        /// </summary>
        private ushort TransactionId
        {
            get
            {
                //自增必须锁住：两个线程同时 ++ 会拿到同一个数
                lock (lockobj)
                {
                    //【前置知识】三元运算符：条件 ? 成立时取的值 : 不成立时取的值——这里是"数到 65535（ushort 天花板）就回 1 重数，没到就先自增再返回"
                    //(ushort) 是强转：字面量 1 默认是 int，返回值类型是 ushort，必须显式转过去
                    return transactionId == ushort.MaxValue ? (ushort)1 : ++transactionId;
                }
            }
        }

        /// <summary>
        /// 拼装"读"报文（出自 7.3）——4 个读方法共用的拼接器，变化的部分（起始/数量/从站/功能码）全在参数里
        /// </summary>
        /// <param name="start">起始地址（报文第 8~9 字节）</param>
        /// <param name="count">数量（报文第 10~11 字节）</param>
        /// <param name="slaveId">从站地址（报文第 7 字节，报文里叫"单元标识符"）</param>
        /// <param name="functionCode">功能码（报文第 8 字节前的那个字节，第 8 字节起是起始地址）</param>
        /// <returns>拼好的 12 字节请求报文</returns>
        private byte[] BuildReadMessageFrame(ushort start, ushort count, byte slaveId, FunctionCode functionCode)
        {
            //【前置知识】TCP 请求 = MBAP 头(7 字节) + 功能码(1) + 起始地址(2) + 数量(2) = 12 字节；
            //MBAP 头 = 事务标识符(2) + 协议标识符(2，恒为 0) + 长度(2)，长度从"单元标识符"那字节起数 = 6
            //创建一个ByteArray对象
            ByteArray sendCommand = new ByteArray();   //sendCommand = 拼帧的暂存，每 Add 一段追加一段，最后 .array 交出去

            //事务处理标识符——必须用大写开头的属性 TransactionId（每次取值会自增）；
            //拿小写字段 transactionId 的话拿到的是死数，不会自增
            sendCommand.Add(TransactionId);

            //协议标识符——Modbus TCP 固定 0
            sendCommand.Add((ushort)0);

            //长度——读请求固定 6（单元标识符 1 + 功能码 1 + 起始 2 + 数量 2）
            sendCommand.Add((ushort)6);

            //站地址（单元标识符）——Add 有多个重载：byte 加 1 个字节，ushort 自动拆成 2 个字节（高位在前）
            sendCommand.Add(slaveId);

            //功能码——枚举本质是数值，但 Add 不收枚举，必须强转成 byte
            sendCommand.Add((byte)functionCode);

            //起始地址
            sendCommand.Add(start);

            //数量
            sendCommand.Add(count);

            //array 属性：把 ByteArray 里攒的字节转成数组交出去
            return sendCommand.array;
        }

        /// <summary>
        /// 拼装"写"报文（出自 7.5）——4 个写方法共用的拼接器，单写（05/06）和多写（0F/10）报文格式不同，各一个分支
        /// </summary>
        /// <param name="start">起始地址</param>
        /// <param name="value">要写入的字节（05 = FF 00/00 00 暗号；06 = 2 字节值；0F/10 = 一串数据）</param>
        /// <param name="slaveId">从站地址（报文里的单元标识符）</param>
        /// <param name="functionCode">功能码——靠它区分走哪个分支</param>
        /// <param name="coilLength">线圈数量，默认 0——只有 0F 写多线圈才要手填（字节数组算不出线圈个数）；其余情况留 0</param>
        /// <returns>拼好的写请求报文</returns>
        private byte[] BuildWriteMessageFrame(ushort start, byte[] value, byte slaveId, FunctionCode functionCode, ushort coilLength = 0)
        {
            //创建一个ByteArray对象
            ByteArray sendCommand = new ByteArray();   //sendCommand = 拼帧的暂存，每 Add 一段追加一段，最后 .array 交出去

            if (functionCode == FunctionCode.WriteSingleCoil || functionCode == FunctionCode.WriteSingleRegister)
            {
                //05/06 分支：单写报文固定 12 字节，长度字段固定 6

                //事务处理标识符
                sendCommand.Add(TransactionId);

                //协议标识符
                sendCommand.Add((ushort)0);

                //长度
                sendCommand.Add((ushort)6);

                //站地址
                sendCommand.Add(slaveId);

                //功能码
                sendCommand.Add((byte)functionCode);

                //起始地址
                sendCommand.Add(start);

                //写入值——value 是字节数组，走 Add(byte[]) 重载，整段追加
                sendCommand.Add(value);
            }
            else if (functionCode == FunctionCode.WriteMultipleCoils || functionCode == FunctionCode.WriteMultipleRegisters)
            {
                //0F/10 分支：多写报文比单写多了数量、字节计数、一串数据

                //事务处理标识符
                sendCommand.Add(TransactionId);

                //协议标识符
                sendCommand.Add((ushort)0);

                //长度——单元标识符1 + 功能码1 + 起始2 + 数量2 + 字节计数1 + 数据N = 7 + N
                sendCommand.Add((ushort)(7 + value.Length));

                //站地址
                sendCommand.Add(slaveId);

                //功能码
                sendCommand.Add((byte)functionCode);

                //起始地址
                sendCommand.Add(start);

                //数量——coilLength 是 0（写寄存器不用手填）就自动算：寄存器个数 = 数据字节数 / 2；
                //写多线圈必须手填线圈个数（从字节数组反推不出线圈数）
                sendCommand.Add(coilLength == 0 ? (ushort)(value.Length / 2) : coilLength);

                //字节计数——数据占几个字节；强转 byte 是因为它在报文里只占 1 个字节
                sendCommand.Add((byte)value.Length);

                //写入值
                sendCommand.Add(value);
            }

            //array 属性：把 ByteArray 里攒的字节转成数组交出去
            return sendCommand.array;
        }

        /// <summary>
        /// 验证返回报文（出自 7.3）——读/写方法共用的验报器，验两样：总长度 + 单元标识符
        /// </summary>
        /// <param name="response">返回的报文</param>
        /// <param name="slaveId">发请求时用的从站地址，用来和报文里的单元标识符比对</param>
        /// <param name="isRead">true=读报文（长度 9+N）；false=写报文（长度固定 12）</param>
        /// <param name="bytelength">数据段字节数（读线圈=几个字节装下这些位；读寄存器=数量×2；写时不用）</param>
        /// <returns>两样都过 = 成功；任何一样不过 = 失败（错误信息里带收到的报文 hex，方便排查）</returns>
        private OperateResult CheckResponse(byte[] response, byte slaveId, bool isRead, ushort bytelength = 0)
        {
            //【前置知识】读应答（01~04）= MBAP 头(7) + 功能码(1) + 字节计数(1) + 数据(N) = 9 + N 字节；
            //写应答（05/06/0F/10）没有数据段，固定 12 字节——所以读和写的"应有长度"算法不同，用 isRead 区分
            //先验证总长度
            int reqLength = isRead ? 9 + bytelength : 12;   //reqLength = 这次应答"应该有"的总字节数

            if (response.Length == reqLength)
            {

            }
            else
            {
                //长度不对：把收到的报文转 hex 附在错误信息里，对着排查
                return OperateResult.CreateFailResult("返回报文长度验证不通过: " + BitConverter.ToString(response));
            }

            //验证单元标识符——它固定在报文第 7 个字节（下标 6：前面是事务2+协议2+长度2）
            if (response[6].Equals(slaveId))
            {

            }
            else
            {
                //单元标识符对不上：应答不是这个从站回的（或报文错位）
                return OperateResult.CreateFailResult("返回报文单元标识符验证不通过: " + BitConverter.ToString(response));
            }

            //两样都过：验证方法没有数据要交，成功结果不带内容
            return OperateResult.CreateSuccessResult();
        }

        /// <summary>
        /// 解析返回报文（出自 7.3）——读/写方法共用的解析器：从报文里挖出数据段
        /// 线圈（isBit=true）：字节→每个位变成一个字节（0x01/0x00）；寄存器：原始字节直接交出去
        /// </summary>
        /// <param name="reponse">返回的报文（⚠️ 参数名 reponse 是教程最终版原样拼写，少个 r，指返回报文；跟视频对照代码时以它为准）</param>
        /// <param name="isBit">true=线圈（按位解析）；false=寄存器（整字节交出）</param>
        /// <returns>成功结果里装着数据段字节数组</returns>
        private OperateResult<byte[]> AnalysisResponseMessage(byte[] reponse, bool isBit)
        {
            //【前置知识】TCP 应答的头 9 字节 = MBAP(7) + 功能码(1) + 字节计数(1)，数据从下标 9 开始直到结尾
            //拿到原始数据——参数依次:从哪个数组截/从第几个字节开始/截几个
            byte[] data = ByteArrayLib.GetByteArrayFromByteArray(reponse, 9, reponse.Length - 9);

            if (isBit)
            {
                //线圈：字节→bool 数组（每字节最低位是线圈 0，第 2 章的规矩）
                bool[] values = BitLib.GetBitArrayFromByteArray(data);   //values = 拆好的 bool 数组：每个线圈一项（最低位是线圈 0）

                //这里不做截取——方法不知道调用方要几个线圈；截取留给调用方 Take(length)。
                //把每个 bool 再变回一个字节（true=0x01 false=0x00），
                //为的是线圈和寄存器统一交 byte[]：解析器返回类型只需一个 OperateResult<byte[]>
                return OperateResult.CreateSuccessResult(values.Select(c => c == true ? (byte)0x01 : (byte)0x00).ToArray());
            }
            else
            {
                //寄存器：要的就是原始字节（每 2 字节 1 个寄存器值，高位在前），直接交出去
                return OperateResult.CreateSuccessResult(data);
            }
        }
    }
}
