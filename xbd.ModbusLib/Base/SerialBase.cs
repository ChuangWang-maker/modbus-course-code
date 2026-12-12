using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using xbd.DataConvertLib;

namespace xbd.ModbusLib
{
    //串口通信类基类（出自 3.1~3.2：所有 RTU 通信的公共本事都在这里，ModbusRTU 继承它）
    public class SerialBase
    {
        //创建一个串口通信对象
        private SerialPort serialPort = null;

        public int ReadTimeOut { get; set; } = 500;     //.NET 读超时：Read() 最多等 500ms
        public int WriteTimeOut { get; set; } = 500;    //.NET 写超时：Write() 最多等 500ms

        //等待时间（3.2）：每轮查收之间睡 20ms——给从站"收到→组织应答→发回来"的反应时间
        public int SleepTime { get; set; } = 20;

        //超时时间（3.2）：发完报文后最多等 1000ms，等不到应答就算"请求超时"
        public int ReceiveTimeOut { get; set; } = 1000;

        //收发锁：同一时刻只允许一个线程做"发送+接收"（SimpleHybirdLock 来自课程资料【03】相关代码）
        private SimpleHybirdLock hybirdLock = new SimpleHybirdLock();

        /// <summary>
        /// 打开串口方法（出自 3.1）
        /// 五步：①已开先关 → ②new 串口对象（四参数）→ ③设 .NET 超时 → ④Open 占口 → ⑤try/catch 包成结果返回
        /// </summary>
        /// <param name="portName"></param>
        /// <param name="baudRate"></param>
        /// <param name="parity"></param>
        /// <param name="dataBits"></param>
        /// <param name="stopBits"></param>
        /// <returns></returns>
        public OperateResult Open(string portName, int baudRate = 9600, Parity parity = Parity.None, int dataBits = 8, StopBits stopBits = StopBits.One)
        //↑ 四参数默认值 = 9600-8-N-1（波特率 9600、8 数据位、无校验、1 停止位）；
        //  注意参数顺序 parity 在 dataBits 前面，和 new SerialPort(...) 的传参顺序一致，写反就错位
        {
            //① 判断串口是否已经打开：开着再 Open 会抛异常，先关掉
            if (serialPort != null && serialPort.IsOpen)
            {
                serialPort.Close();
            }

            //② 实例化串口通信对象（端口名、波特率、校验位、数据位、停止位）
            this.serialPort = new SerialPort(portName, baudRate, parity, dataBits, stopBits);

            //③ 设置串口的 .NET 超时属性（毫秒）
            this.serialPort.ReadTimeout = ReadTimeOut;
            //⚠️ 视频里这行写成了 this.serialPort.ReadTimeout = WriteTimeOut;（左边属性名笔误，
            //   .NET 的 WriteTimeout 一直没被赋值；两值同为 500 不影响运行）。这里已按正确写法修正。
            this.serialPort.WriteTimeout = WriteTimeOut;

            try
            {
                //④ 打开串口：真正占用 COM 口；口不存在/被占用会抛异常跳进 catch
                this.serialPort.Open();

                //⑤ 成功 → 成功结果（IsSuccess=true，无数据可装）
                return OperateResult.CreateSuccessResult();
            }
            catch (Exception ex)
            {
                //失败 → 失败结果，Message 装异常信息（比如"COM3 不存在"），调用方看 IsSuccess 就知道没开成
                return OperateResult.CreateFailResult(ex.Message);
            }
        }

        //关闭串口：判空 + 判开才关（没 new 过、已经关着都不用再关）
        public void Close()
        {
            if (this.serialPort != null && this.serialPort.IsOpen)
            {
                this.serialPort.Close();
            }
        }

        /// <summary>
        /// 发送并接收（出自 3.2）——整个库的地基：3.4~3.10 所有读写方法都是
        /// "拼好报文 → 交给它 → 拿回从站原始应答"。它不懂 Modbus，只管"送到 + 收回 + 超时"。
        /// 六步：①加锁排队 → ②发报文 → ③记发送时刻 → ④睡20ms后循环查收 → ⑤没新字节三岔口 → ⑥攒的字节包成功结果
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public OperateResult<byte[]> SendAndReceive(byte[] request)
        {
            //① 加锁：有人在收发就卡在这一行等，轮到我才继续
            hybirdLock.Enter();

            //定义一个内存流：攒从站回的字节（攒完一次性 ToArray 变数组）
            MemoryStream stream = new MemoryStream();

            try
            {
                //② 发送报文：整条 request 一次性发出（0=从第 0 个字节起，request.Length=发全部）
                this.serialPort.Write(request, 0, request.Length);

                //③ 记下发送时刻——接收超时从这里起算
                DateTime start = DateTime.Now;

                //定义一个Buffer：读缓冲区用的暂存数组（一次最多搬 1024 字节）
                byte[] buffer = new byte[1024];

                while (true)
                {
                    //先睡 20ms（SleepTime）再查：从站不是秒回的
                    Thread.Sleep(SleepTime);

                    if (this.serialPort.BytesToRead > 0)
                    {
                        //④ 缓冲区有货：把这一轮到的字节【全部】读走（Read 返回值 count = 实际读到几个），
                        //   追加进内存流。串口读取是读 .NET 收好的接收缓冲区，不是直接从线上拿
                        int count = this.serialPort.Read(buffer, 0, this.serialPort.BytesToRead);
                        stream.Write(buffer, 0, count);
                    }
                    else
                    {
                        //⑤ 一轮没新字节，走三岔口——
                        //判断是否超时：距发送已超 1000ms → 释放流 + 返回失败"请求超时"（不管攒了半截什么都不算数）
                        if ((DateTime.Now - start).TotalMilliseconds > this.ReceiveTimeOut)
                        {
                            stream.Dispose();
                            return OperateResult.CreateFailResult<byte[]>("请求超时");
                        }
                        //读取完了：没新字节但之前收到过 → 从站话说完了，跳出循环
                        else if (stream.Length > 0)
                        {
                            break;
                        }
                        //继续读取：没超时也没收到过任何字节（从站还没开始回）→ 回去接着睡接着查
                        else
                        {
                            continue;
                        }
                    }
                }

                //⑥ 攒的字节变成数组，包进成功结果返回（只是原始应答，还没解析——解析在 3.4+ 各读写方法里）
                byte[] response = stream.ToArray();
                stream.Dispose();

                //⚠️ 视频里写的是 CreateSuccessResult(request)——把自己发出去的请求当结果返回了，
                //   应为 response（收到的应答字节）。此处已按正确写法修正。
                return OperateResult.CreateSuccessResult(response);
            }
            catch (Exception ex)
            {
                //串口中途出异常（比如线被拔了）→ 失败结果，Message 装异常信息
                return OperateResult.CreateFailResult<byte[]>(ex.Message);
            }
            finally
            {
                //不管正常返回、超时返回还是抛异常，锁都保证交出去——下一个调用者不会卡死
                hybirdLock.Leave();
            }
        }
    }
}
