using System;
using System.Collections.Generic;
using System.IO;                //⚠️ 7.2 的 MemoryStream 在这个命名空间（VS 自动补全，帧里没拍到最终 using 区）
using System.Linq;
using System.Net;               //⚠️ IPAddress 在这个命名空间里（视频靠 VS 自动补全，帧里没拍到最终 using 区；少了这行 IPAddress 编译不过）
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using xbd.DataConvertLib;

namespace xbd.ModbusLib
{
    //TCP 通信类基类（出自 7.1：所有 ModbusTCP 通信的公共本事都在这里，后面的 ModbusTCP 类会继承它——对标 SerialBase 之于 ModbusRTU）
    public class TCPBase
    {
        //Socket
        //学习注：TcpClient 是 .NET 对 Socket 的 TCP 专用封装（Socket 更底层，TCP/UDP 都能做；这里只做 TCP，用封装好的就行）
        private TcpClient tcpClient;

        /// <summary>
        /// 发送超时时间
        /// </summary>
        public int SendTimeOut { get; set; } = 500;     //学习注：默认 500ms——发送 500ms 内发不出去就报错（对标串口的 WriteTimeOut）

        /// <summary>
        /// 接收超时时间
        /// </summary>
        public int ReceiveTimeOut { get; set; } = 500;  //学习注：默认 500ms——读取 500ms 内收不到任何数据就报错（对标串口的 ReadTimeOut）

        /// <summary>
        /// 连接超时时间
        /// </summary>
        public int ConnectTimeOut { get; set; } = 2000; //学习注：默认 2000ms——连接最多试 2 秒，成不成都给结果（串口没有这一项，TCP 特有）

        /// <summary>
        /// 最大等待时间
        /// </summary>
        public int MaxWaitTime { get; set; } = 2000;    //学习注：默认 2000ms——7.2 的 SendAndReceive 用：收应答可能一次收不完，多收几次，总共最多等 2 秒

        //锁对象
        //学习注：SimpleHybirdLock 来自课程资料（Helper\SimpleHybirdLock.cs）——Enter/Leave 夹住整个收发过程，防止两个线程同时收发把应答串位
        private SimpleHybirdLock simpleHybirdLock = new SimpleHybirdLock();

        /// <summary>
        /// 建立连接
        /// </summary>
        /// <param name="ip"></param>
        /// <param name="port"></param>
        /// <returns></returns>
        public OperateResult Connect(string ip, int port)
        {
            //① 实例化TcpClient对象
            this.tcpClient = new TcpClient();

            try
            {
                //② 异步连接：IP 字符串先转成 IPAddress 类型；.Wait(ConnectTimeOut) = 最多等 2000ms，
                //   等到了往下走，等不到也往下走——连没连上由 ④ 的 Connected 属性判断
                this.tcpClient.ConnectAsync(IPAddress.Parse(ip), port).Wait(ConnectTimeOut);
            }
            catch (Exception ex)
            {
                //③ 连接过程抛异常（IP 格式非法、网络不通等）→ 把异常信息装进失败结果返回
                return OperateResult.CreateFailResult(ex.Message);
            }

            //④ 判断是否真的连上了
            if (this.tcpClient.Connected)
            {
                //设置超时时间
                //学习注：左边是 .NET TcpClient 自带属性（Timeout 的 o 小写），右边是本类属性（TimeOut 的 O 大写）——就差一个字母，别混
                this.tcpClient.SendTimeout = this.SendTimeOut;
                this.tcpClient.ReceiveTimeout = this.ReceiveTimeOut;
                return OperateResult.CreateSuccessResult();
            }
            else
            {
                //⚠️ 这行提示文案在视频里被智能提示弹窗+代码折叠挡住，全程没完整露出；
                //   按老师口述（"规定时间内没有连接上"=连接超时）定为"连接超时"，文案可自行修改，不影响逻辑
                return OperateResult.CreateFailResult("连接超时");
            }
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public void DisConnect()
        {
            //学习注：先判 null——还没 Connect 过时 tcpClient 是 null，直接调 Close() 会空指针
            if (this.tcpClient!=null)
            {
                this.tcpClient.Close();
            }
        }

        /// <summary>
        /// 发送并接收方法
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public OperateResult<byte[]> SendAndReceive(byte[] request)
        {
            //① 进锁：同一时刻只允许一个线程做"发送+接收"（对标 SerialBase 的收发锁）
            simpleHybirdLock.Enter();

            MemoryStream memoryStream = new MemoryStream();

            //try 包住全部收发动作：中途出任何异常都会跳到 ⑨ 返回失败，不会崩程序
            try
            {
                //② 发送请求：TcpClient 本身没有发数据的方法，要先 GetStream() 拿到网络流（NetworkStream），再用 Write 写出去
                this.tcpClient.GetStream().Write(request, 0, request.Length);   //参数依次:发哪个数组/从数组第几个字节开始(0=从头)/发几个——整条 request 原样发出

                //③ 记下发送时刻——后面算"总共等了多久"全靠它
                DateTime start = DateTime.Now;

                byte[] buffer = new byte[1024];     //学习注：1024 字节的临时数组——每轮从网络读出的字节先放这里

                //【前置知识】TCP 会把应答拆成小段、分几次送达——任何一次 Read 都只能读到"此刻已到达的"，所以收一条应答必须循环着收
                //收应答循环：Available>0 就 Read 进 buffer、再追加进 memoryStream；没数据时三选一——超 2 秒放弃 / 收完了跳出 / 继续等（④~⑦ 都在这圈里跑）
                while (true)
                {
                    //④ Available = 对方的应答已经到了几个字节——大于 0 就用 Read 读进 buffer
                    if (this.tcpClient.Available > 0)
                    {
                        int count = this.tcpClient.GetStream().Read(buffer, 0, this.tcpClient.Available);   //参数依次:装进哪个数组(buffer)/从 buffer 第几个字节开始/最多读几个;返回值count=实际读到几个

                        memoryStream.Write(buffer, 0, count);   //参数依次:写到哪个流(memoryStream)/从 buffer 第几个字节开始取/取几个——把 buffer 里前 count 个真数据追加进 memoryStream
                    }
                    else
                    {
                        //判断是否超时
                        //⑤ 没数据可读——先查总时长：离发送已超过 MaxWaitTime(2秒) 就放弃，返回"请求超时"
                        if ((DateTime.Now - start).TotalMilliseconds > this.MaxWaitTime)
                        {
                            memoryStream.Dispose();
                            return OperateResult.CreateFailResult<byte[]>("请求超时");   //参数=失败原因文字
                        }
                        //读取完了
                        //⑥ 之前读到过数据（Length>0）、这一轮又读不到了 → 应答接收完毕，跳出循环
                        else if (memoryStream.Length > 0)
                        {
                            break;
                        }
                        //继续读取
                        //⑦ 一次都没读到、也没超时 → 接着回去查（注意：这里没有 Sleep，是紧循环空转）
                        else
                        {
                            continue;
                        }
                    }
                }

                //⑧ 把攒下来的字节变成应答数组，释放内存流，返回成功
                byte[] response = memoryStream.ToArray();

                memoryStream.Dispose();

                return OperateResult.CreateSuccessResult(response);   //参数=要带回给调用者的结果(应答数组)
            }
            catch (Exception ex)
            {
                //⑨ 发送或接收途中抛异常（连接被断开等）→ 异常信息装进失败结果返回
                return OperateResult.CreateFailResult<byte[]>(ex.Message);   //参数=失败原因文字(异常信息)
            }
            finally
            {
                //⑩ 不管成功失败都要解锁
                simpleHybirdLock.Leave();
            }
        }
    }
}
