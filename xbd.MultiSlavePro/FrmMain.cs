using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using xbd.DataConvertLib;
using xbd.ModbusLib;

namespace xbd.MultiSlavePro
{
    public partial class FrmMain : Form
    {
        public FrmMain()
        {
            InitializeComponent();

            cts = new CancellationTokenSource();//⚠️ 视频没拍到这一行，没有它 cts 是 null，循环一跑就崩；是我按上下文补的

            //打开串口：老师的电脑上是 COM3，这台机器的虚拟串口对是 COM30↔COM31，本程序当主站用 COM30
            var result = modbus.Open("COM30");

            if (result.IsSuccess)
            {
                //开一个后台线程专门跑轮询，不卡界面；ReadData 里的 while 会一直转
                Task.Run(() =>
                {
                    ReadData();
                });
            }
            else
            {
                MessageBox.Show("打开串口失败：" + result.Message, "打开串口");
            }
        }

        /// <summary>
        /// 轮询读取三个从站：一个 while 循环里挨个发三条请求（1 号→2 号→10 号），把结果填到界面上
        /// </summary>
        private void ReadData()
        {
            while (!cts.IsCancellationRequested)
            {
                //先读取1号从站：从 0 号线圈读 5 个，最后这个 1 就是从站地址——换从站就是换这里
                var slave1Result = modbus.ReadCoils(0, 5, 1);

                this.Invoke(new Action(() =>
                {
                    if (slave1Result.IsSuccess)
                    {
                        //按 Tag 找到每盏灯是第几路（0~4），真亮绿、假保持红
                        foreach (var item in this.gb_Slave1.Controls.OfType<Label>())
                        {
                            if (item.Tag != null && item.Tag.ToString().Length > 0)
                            {
                                item.BackColor = slave1Result.Content[Convert.ToInt32(item.Tag.ToString())] ? Color.Lime : Color.Red;
                            }
                        }
                    }
                }));

                //再读取2号从站：从 0 号寄存器读 2 个（湿度、温度），从站地址是 2
                var slave2Result = modbus.ReadHoldingRegisters(0, 2, 2);

                this.Invoke(new Action(() =>
                {
                    if (slave2Result.IsSuccess)
                    {
                        //湿度在 Content 开头 2 个字节，原值 340 表示 34.0%，所以乘 0.1 再显示
                        this.lbl_Humidity.Text = (ShortLib.GetShortFromByteArray(slave2Result.Content, 0) * 0.1f).ToString();
                        //温度在 Content 第 3 个字节起 2 个字节，同样 ×10 存的，乘 0.1 换回真实值
                        this.lbl_Temp.Text = (ShortLib.GetShortFromByteArray(slave2Result.Content, 2) * 0.1f).ToString();
                    }
                }));

                //最后读取3号从站：从 2 号寄存器连读 8 个（4 个浮点数，一个浮点占 2 个寄存器），从站地址是 10
                var slave3Result = modbus.ReadHoldingRegisters(2, 8, 10);

                this.Invoke(new Action(() =>
                {
                    if (slave3Result.IsSuccess)
                    {
                        //8 个寄存器就是 16 个字节，4 个浮点数各占 4 个字节，从第 0、4、8、12 字节取
                        this.lbl_PreIn.Text = FloatLib.GetFloatFromByteArray(slave3Result.Content, 0).ToString("f2");
                        this.lbl_PreOut.Text = FloatLib.GetFloatFromByteArray(slave3Result.Content, 4).ToString("f2");
                        this.lbl_TempIn1.Text = FloatLib.GetFloatFromByteArray(slave3Result.Content, 8).ToString("f2");
                        this.lbl_TempIn2.Text = FloatLib.GetFloatFromByteArray(slave3Result.Content, 12).ToString("f2");
                    }
                }));
            }
        }

        //创建通信对象
        private ModbusRTU modbus = new ModbusRTU();//和主程序同一个通信类，一条串口线挂三个从站，共用这一个对象

        private CancellationTokenSource cts;//轮询的停止开关，IsCancellationRequested 为 true 时 while 结束（本课没做停止按钮，先占位）

        /// <summary>
        /// 5 盏灯共用的点击事件：点哪盏灯，就把那路灯圈写成相反的状态（绿的写成 0、红的写成 1）。
        /// 例：点 0 号灯（现在是红色），发出 01 05 00 00 FF 00 8C 3A，把 1 号从站的 0 号线圈写成 true，从站原样返回这条报文，灯下一轮轮询变绿
        /// </summary>
        /// <param name="sender">被点的那个控件，5 盏灯都走这一个方法，用它的 Tag 区分是第几路</param>
        /// <param name="e">事件自带的参数，这里用不到</param>
        private void Common_Label_Click(object sender, EventArgs e)
        {
            //sender 就是"谁被点了"。is 的写法一步做两件事：判断它是不是 Label，是的话顺便把它转成 Label 类型的 label 变量
            if (sender is Label label)
            {
                //Tag 有值才往下走：5 盏灯的 Tag 是 "0"~"4"，窗体上其他没有 Tag 的 Label 点了不响应
                if (label.Tag != null && label.Tag.ToString().Length > 0)
                {
                    //把 Tag 里的 "0"~"4" 变成数字，就是要写的线圈号（写报文里的 00 00~00 04）
                    ushort address = Convert.ToUInt16(label.Tag.ToString());

                    //现在绿（Lime）说明线圈已是 1，这次写 false；是红就写 true——点一下翻一次
                    bool value = label.BackColor == Color.Lime ? false : true;
                    //老师注释掉的等价写法：bool value = label.BackColor != Color.Lime;

                    //写单个线圈：线圈号、要写的值、最后这个 1 是从站地址
                    modbus.WriteSingleCoil(address, value, 1);
                }
            }
        }
    }
}
