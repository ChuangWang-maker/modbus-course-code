using System;
using System.Collections.Generic;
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
    }
}
