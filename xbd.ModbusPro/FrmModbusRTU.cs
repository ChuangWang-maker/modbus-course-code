using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using xbd.DataConvertLib;
using xbd.ModbusLib;

namespace xbd.ModbusPro
{
    public partial class FrmModbusRTU : Form
    {
        public FrmModbusRTU()
        {
            InitializeComponent();//按设计器里画好的样子创建界面

            InitParam();//界面建好后，给各个控件填上默认值
        }

        private byte slaveId = 1;//从站地址
        private ushort start = 0;//起始地址
        private ushort count = 1;//读取数量
        private DataType dataType;//数据类型，即“数据类型”下拉框里选的那一项
        private StoreArea storeArea;//存储区，即“存储区”下拉框里选的那一项
        private DataFormat dataFormat;//大小端，即“大小端”下拉框里选的那一项
        private OperateResult<bool[]> rcResult;//读线圈的结果：IsSuccess 是成没成，Content 是读到的每个线圈的通断，Message 是失败原因
        private OperateResult<byte[]> rrResult;//读寄存器的结果：IsSuccess 是成没成，Content 是读到的字节（一个寄存器占 2 个字节），Message 是失败原因
        private OperateResult wResult;//写入的结果：IsSuccess 是成没成，Message 是失败原因。写成功时从站不返回数据，所以它没有 Content
        private ModbusRTU modbus = new ModbusRTU();//串口通信对象
        private bool isConnected = false;//串口是否已打开

        //初始化通信参数
        private void InitParam()
        {
            // 让“说明”这一列占满列表剩下的宽度：列表总宽减去第 1 列的宽，再留 20 的边
            this.lst_Info.Columns[1].Width = this.lst_Info.Width - this.lst_Info.Columns[0].Width - 20;

            //初始化端口号
            string[] portList = SerialPort.GetPortNames();//读取设备管理器里现有的串口名，如 "COM1"、"COM3"

            if (portList.Length > 0)//一台串口都没有时下拉框留空，不报错
            {
                this.cmb_PortName.Items.AddRange(portList);//把读到的串口名填进“端口号”下拉框
                this.cmb_PortName.SelectedIndex = 0;//默认选中第 1 个串口
            }

            //初始化波特率
            this.cmb_BaudRate.Items.AddRange(new string[] { "4800", "9600", "19200", "38400" });//给“波特率”下拉框填 4 档
            this.cmb_BaudRate.SelectedIndex = 1;//默认选中第 2 个，即 9600

            //初始化校验位
            this.cmb_Parity.Items.AddRange(Enum.GetNames(typeof(Parity)));//把校验位的全部选项名填进“校验位”下拉框
            this.cmb_Parity.SelectedIndex = 0;//默认选中第 1 个，即 None

            //初始化数据位
            this.cmb_DataBits.Items.AddRange(new string[] { "7", "8" });//给“数据位”下拉框填 7、8 两档
            this.cmb_DataBits.SelectedIndex = 1;//默认选中第 2 个，即 8

            //初始化停止位
            this.cmb_StopBits.Items.AddRange(Enum.GetNames(typeof(StopBits)));//把停止位的全部选项名填进“停止位”下拉框
            this.cmb_StopBits.SelectedIndex = 1;//默认选中第 2 个，即 One

            //初始化大小端
            this.cmb_DataFormat.Items.AddRange(Enum.GetNames(typeof(DataFormat)));//把 ABCD、BADC、CDAB、DCBA 四个选项名填进“大小端”下拉框
            this.cmb_DataFormat.SelectedIndex = 0;//默认选中第 1 个，即 ABCD

            //初始化存储区
            this.cmb_StoreArea.Items.AddRange(Enum.GetNames(typeof(StoreArea)));//把四个存储区的选项名填进“存储区”下拉框
            this.cmb_StoreArea.SelectedIndex = 0;//默认选中第 1 个，即输出线圈0x

                //初始化数据类型
                this.cmb_DataType.Items.AddRange(Enum.GetNames(typeof(DataType)));//把数据类型的全部选项名填进“数据类型”下拉框
                this.cmb_DataType.SelectedIndex = 0;//默认选中第 1 个，即 Bool

            //初始化TextBox
            this.txt_SlaveId.Text = slaveId.ToString();//“从站地址”文本框显示默认值 1
            this.txt_Start.Text = start.ToString();//“起始地址”文本框显示默认值 0
            this.txt_Count.Text = count.ToString();//“读取数量”文本框显示默认值 1
        }

        // 点“打开串口”按钮时执行
        private void btn_Open_Click(object sender, EventArgs e)
        {
            if (isConnected)//串口已经是打开的
            {
                AddLog(1, "串口已经打开");//在列表里写一条提示，1 用警告图标
                return;//后面的代码不执行，这一行就退出本方法
            }

            // 把“校验位”下拉框里选的文字变回枚举值，true 表示不管大小写
            Parity parity = (Parity)Enum.Parse(typeof(Parity), this.cmb_Parity.Text.Trim(), true);
            // 把“停止位”下拉框里选的文字变回枚举值，true 表示不管大小写
            StopBits stopBits = (StopBits)Enum.Parse(typeof(StopBits), this.cmb_StopBits.Text.Trim(), true);

            // 按界面上选的 5 个参数打开串口：端口号、波特率、校验位、数据位、停止位
            var result = modbus.Open(this.cmb_PortName.Text, Convert.ToInt32(this.cmb_BaudRate.Text), parity, Convert.ToInt32(this.cmb_DataBits.Text), stopBits);

            if (result.IsSuccess)//串口打开成功
            {
                AddLog(0, "串口打开成功");//0 用信息图标
                isConnected = true;//记下串口现在是打开的
            }
            else//串口没打开，result.Message 是失败原因
            {
                AddLog(2, "串口打开失败：" + result.Message);//2 用错误图标
            }
        }

        // 点“关闭串口”按钮时执行
        private void btn_Close_Click(object sender, EventArgs e)
        {
            if (isConnected)//串口现在是打开的才关
            {
                modbus.Close();//关闭串口
                isConnected = false;//记下串口现在是关着的
                AddLog(0, "串口关闭成功");//0 用信息图标
            }
        }

        // 存储区下拉框的四个选项，名字里的数字是存储区编号
        public enum StoreArea
        {
            输出线圈0x,
            输入线圈1x,
            输入寄存器3x,
            保持型寄存器4x
        }

        /// <summary>
        /// 在列表最上面加一行日志：第 1 列是当前时间，第 2 列是日志内容
        /// </summary>
        /// <param name="index">图标编号：0 是信息图标，1 是警告图标，2 是错误图标</param>
        /// <param name="log">日志内容</param>
        private void AddLog(int index, string log)
        {
            // 新建一行，第 1 列填当前时间，格式如 2026-12-12 15:30:05
            ListViewItem listViewItem = new ListViewItem(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), index);
            listViewItem.SubItems.Add(log);//给这一行加第 2 列，填日志内容

            //往后面添加
            //this.lst_Info.Items.Add(listViewItem);

            //往前面插入
            this.lst_Info.Items.Insert(0, listViewItem);//把这一行插到列表第 1 行的位置，0 表示最上面

        }

        // 点“写入数据”按钮时执行
        private void btn_WriteData_Click(object sender, EventArgs e)
        {
            // CommonVerify() 检查界面上的参数，4 项都合格返回 true，有一项不合格就往日志里写一条提示并返回 false
            if (CommonVerify())
            {
                // 取“写入值”文本框里的文字，Trim() 去掉前后的空格。例：写入值填的是 1，writeValue 就是 "1"
                string writeValue = this.txt_Write.Text.Trim();
                // 写入值没填（填了空格，Trim() 之后文字长度是 0）时不往下走，日志里写一条提示
                // 不拦的话：写线圈时会把空文字当成 1 个 0 去写，写寄存器时 GetShortArrayFromString 会报错
                if (writeValue.Length == 0)
                {
                    AddLog(1, "写入失败：写入值不能为空");//1 用警告图标
                    return;//结束这个方法，不执行下面的 switch
                }
                switch (dataType)//按“数据类型”下拉框里选的类型，决定怎么写
                {
                    case DataType.Bool://选的是 Bool，写线圈
                        WriteBool(storeArea, slaveId, start, writeValue);//去写线圈，写的结果由 WriteBool 写进日志列表
                        break;//跳出 switch
                    case DataType.Short://选的是 Short，写寄存器
                        WriteShort(storeArea, slaveId, start, writeValue);//去写寄存器，写的结果由 WriteShort 写进日志列表
                        break;//跳出 switch
                    case DataType.UShort://选的是 UShort，写寄存器
                        WriteUShort(storeArea, slaveId, start, writeValue);//去写寄存器，写的结果由 WriteUShort 写进日志列表
                        break;//跳出 switch
                    case DataType.Int://选的是 Int，写寄存器
                        WriteInt(storeArea, slaveId, start, writeValue);//去写寄存器，写的结果由 WriteInt 写进日志列表
                        break;//跳出 switch
                    case DataType.UInt://选的是 UInt，写寄存器
                        WriteUInt(storeArea, slaveId, start, writeValue);//去写寄存器，写的结果由 WriteUInt 写进日志列表
                        break;//跳出 switch
                    case DataType.Float://选的是 Float，写寄存器
                        WriteFloat(storeArea, slaveId, start, writeValue);//去写寄存器，写的结果由 WriteFloat 写进日志列表
                        break;//跳出 switch
                    case DataType.Double://这个类型的写入方法还没写，后面几课再填
                        AddLog(1, "写入失败：暂不支持该数据类型");//1 用警告图标
                        break;
                    case DataType.Long://这个类型的写入方法还没写，后面几课再填
                        AddLog(1, "写入失败：暂不支持该数据类型");//1 用警告图标
                        break;
                    case DataType.ULong://这个类型的写入方法还没写，后面几课再填
                        AddLog(1, "写入失败：暂不支持该数据类型");//1 用警告图标
                        break;
                    case DataType.String://这个类型的写入方法还没写，后面几课再填
                        AddLog(1, "写入失败：暂不支持该数据类型");//1 用警告图标
                        break;
                    case DataType.ByteArray://这个类型的写入方法还没写，后面几课再填
                        AddLog(1, "写入失败：暂不支持该数据类型");//1 用警告图标
                        break;
                    case DataType.HexString://这个类型的写入方法还没写，后面几课再填
                        AddLog(1, "写入失败：暂不支持该数据类型");//1 用警告图标
                        break;
                    default://选的是“数据类型”下拉框里没列到的类型（正常点选时走不到这里）
                        AddLog(1, "写入失败：暂不支持该数据类型");//1 用警告图标
                        break;
                }
            }
        }

        // 点“读取数据”按钮时执行
        private void btn_ReadData_Click(object sender, EventArgs e)
        {
            // CommonVerify() 检查界面上的参数，4 项都合格返回 true，有一项不合格就往日志里写一条提示并返回 false
            if (CommonVerify())
            {
                switch (dataType)//按“数据类型”下拉框里选的类型，决定怎么读
                {
                    case DataType.Bool://选的是 Bool，读线圈
                        ReadBool(storeArea, slaveId, start, count);//去读线圈，读到的结果由 ReadBool 写进日志列表
                        break;//跳出 switch
                    case DataType.Short://选的是 Short，读寄存器
                        ReadShort(storeArea, slaveId, start, count);//去读寄存器，读到的结果由 ReadShort 写进日志列表
                        break;
                    case DataType.UShort:
                        break;
                    case DataType.Int:
                        break;
                    case DataType.UInt:
                        break;
                    case DataType.Float:
                        break;
                    case DataType.Double:
                        break;
                    case DataType.Long:
                        break;
                    case DataType.ULong:
                        break;
                    case DataType.String:
                        break;
                    case DataType.ByteArray:
                        break;
                    case DataType.HexString:
                        break;
                    default://选的是“数据类型”下拉框里没列到的类型（正常点选时走不到这里）
                        AddLog(1, "读取失败，暂时不支持该类型");//1 用警告图标
                        break;
                }
            }
        }

        /// <summary>
        /// 读线圈：从站返回的每个线圈是通还是断，用空格隔开写进日志列表。
        /// </summary>
        /// <param name="storeArea">存储区，只支持“输出线圈0x”和“输入线圈1x”，选寄存器会在日志里写“暂时不支持该存储区”</param>
        /// <param name="slaveId">从站地址，读命令报文的第 1 个字节</param>
        /// <param name="start">从几号线圈开始读，报文里的第 2、3 个字节</param>
        /// <param name="count">要读的线圈个数，报文里的第 4、5 个字节</param>
        private void ReadBool(StoreArea storeArea, byte slaveId, ushort start, ushort count)
        {
            switch (storeArea)//按“存储区”下拉框里选的存储区，决定调哪个读方法
            {
                case StoreArea.输出线圈0x://选的是“输出线圈0x”
                    rcResult = modbus.ReadCoils(start, count, slaveId);//读输出线圈（功能码 01），结果存进 rcResult
                    break;
                case StoreArea.输入线圈1x://选的是“输入线圈1x”
                    rcResult = modbus.ReadInputs(start, count, slaveId);//读输入线圈（功能码 02），结果存进 rcResult
                    break;
                default://选的是“输入寄存器3x”或“保持型寄存器4x”，寄存器不能用读线圈的方法读
                    // 不发命令，直接做一个失败的结果，失败原因就是引号里这句话
                    rcResult = OperateResult.CreateFailResult<bool[]>("读取失败，暂时不支持该存储区");
                    AddLog(1, "读取失败，暂时不支持该存储区");//1 用警告图标
                    break;
            }

            if (rcResult.IsSuccess)//读取成功
            {
                // rcResult.Content 是 bool 数组，一个线圈占一项，通是 True，断是 False
                // GetStringFromValueArray 把数组拼成一个字符串，各项之间用空格隔开，如 "True False True"
                AddLog(0, "读取成功：" + StringLib.GetStringFromValueArray(rcResult.Content));//0 用信息图标
            }
            else//读取没成，rcResult.Message 是失败原因
            {
                AddLog(1, "读取失败：" + rcResult.Message);//1 用警告图标
            }
        }

            /// <summary>
            /// 读寄存器，每个寄存器按有符号 16 位整数（short）解读，结果写进日志列表。
            /// 例：起始地址 0、读取数量 2，从站的 0 号寄存器是 1、1 号寄存器是 -2，日志写“读取成功：1 -2”。
            /// </summary>
            /// <param name="storeArea">存储区，只支持“输入寄存器3x”和“保持型寄存器4x”，选线圈会在日志里写“暂时不支持该存储区”</param>
            /// <param name="slaveId">从站地址，读命令报文的第 1 个字节</param>
            /// <param name="start">从几号寄存器开始读，报文里的第 2、3 个字节</param>
            /// <param name="count">要读的寄存器个数，报文里的第 4、5 个字节</param>
            private void ReadShort(StoreArea storeArea, byte slaveId, ushort start, ushort count)
            {
                switch (storeArea)//按“存储区”下拉框里选的存储区，决定调哪个读方法
                {
                    case StoreArea.输入寄存器3x://选的是“输入寄存器3x”
                        rrResult = modbus.ReadInputRegisters(start, count, slaveId);//读输入寄存器（功能码 04），结果存进 rrResult
                        break;
                    case StoreArea.保持型寄存器4x://选的是“保持型寄存器4x”
                        rrResult = modbus.ReadHoldingRegisters(start, count, slaveId);//读保持寄存器（功能码 03），结果存进 rrResult
                        break;
                    default://选的是“输出线圈0x”或“输入线圈1x”，线圈不能用读寄存器的方法读
                        rrResult = OperateResult.CreateFailResult<byte[]>("暂时不支持该存储区");//不发命令，直接做一个失败的结果
                        break;
                }

                if (rrResult.IsSuccess)//读取成功
                {
                    // rrResult.Content 是字节数组，一个寄存器占 2 个字节，例：00 01 FF FE
                    // GetShortArrayFromByteArray 按“大小端”下拉框的顺序把每 2 个字节拼成 1 个 short，例：1 -2
                    // GetStringFromValueArray 把 short 数组拼成一个字符串，各数之间用空格隔开，例："1 -2"
                    AddLog(0, "读取成功：" + StringLib.GetStringFromValueArray(ShortLib.GetShortArrayFromByteArray(rrResult.Content, dataFormat)));//0 用信息图标
                }
                else//读取没成，rrResult.Message 是失败原因
                {
                    AddLog(1, "读取失败：" + rrResult.Message);//1 用警告图标
                }
            }

            /// <summary>
        /// 写线圈的通断：写入值里有 1 个值就写 1 个线圈，有多个值就一次写多个线圈，结果写进日志列表
        /// 例：从站地址 1、起始地址 0、写入值 1，调用 WriteBool(storeArea, 1, 0, "1")，把从站的 0 号线圈写成通：
        ///   发 01 05 00 00 FF 00 8C 3A
        ///      01     从站地址：1 号从站
        ///      05     功能码：写一个输出线圈
        ///      00 00  要写的是 0 号线圈（00 是高字节，后面那个 00 是低字节）
        ///      FF 00  要写成的值：FF 00 是通，00 00 是断
        ///      8C 3A  校验码
        ///   收 01 05 00 00 FF 00 8C 3A（从站把这 8 个字节原样发回来，表示写好了）
        ///   日志写“写入成功”
        /// 写入值填 0，发的是 01 05 00 00 00 00 CD CA，从站的 0 号线圈写成断。
        /// 写入值填 "1 0 1 1"，调用 WriteBool(storeArea, 1, 0, "1 0 1 1")，把从站的 0~3 号 4 个线圈写成通、断、通、通：
        ///   发 01 0F 00 00 00 04 01 0D FF 53
        ///      01     从站地址：1 号从站
        ///      0F     功能码：写多个输出线圈
        ///      00 00  从 0 号线圈开始写（00 是高字节，后面那个 00 是低字节）
        ///      00 04  要写的线圈个数：4 个
        ///      01     后面跟着 1 个字节的写入数据
        ///      0D     写入数据：4 个线圈装在这 1 个字节里，0D 是二进制的 0000 1101，从右往左数 4 位是 1、0、1、1，对应 0~3 号线圈
        ///      FF 53  校验码
        ///   收 01 0F 00 00 00 04 54 08（从站把前 6 个字节原样发回来，再加上自己的校验码，表示写好了）
        ///   日志写“写入成功”
        /// 写入值填 "1 0 1"，起始地址填 2，发的是 01 0F 00 02 00 03 01 05 36 94，把从站的 2~4 号 3 个线圈写成通、断、通。
        /// 3 个线圈也占 1 个字节，这个字节的高 5 位没有用到，补 0
        /// 写入值不填时按 1 个 0 处理，把从站 start 号线圈写成断
        /// 存储区选“保持型寄存器4x”时写的不是线圈，是寄存器里的某一位，写入值只能填 1 个数，“读取数量”框这时填位序号（0~15）：
        /// 例：0 号寄存器现在的值是 1，从站地址 1、起始地址 0、读取数量 3、写入值 1，调用 WriteBool(storeArea, 1, 0, "1")，把 0 号寄存器的第 3 位写成 1：
        ///   ① 先读出 0 号寄存器现在的值：发 01 03 00 00 00 01 84 0A，收 01 03 02 00 01 79 84（00 01 就是 0 号寄存器现在的值）
        ///   ② 把 00 01 的第 3 位改成 1，变成 00 09
        ///   ③ 写回去：发 01 06 00 00 00 09 49 CC，收 01 06 00 00 00 09 49 CC（从站原样发回来，表示写好了）
        ///   日志写“写入成功”
        /// 存储区选“保持型寄存器4x”时写入值填 "1 0" 发不了报文，日志写“写入失败：寄存器位写入只支持单个写入”
        /// </summary>
        /// <param name="storeArea">存储区，“输出线圈0x”写线圈的通断，“保持型寄存器4x”写寄存器里的某一位，选“输入线圈1x”“输入寄存器3x”会在日志里写“写入失败：该存储区暂时不支持写入”</param>
        /// <param name="slaveId">从站地址，发出去的报文的第 1 个字节，例子里是 01</param>
        /// <param name="start">要写的线圈的线圈号，报文的第 2、3 个字节，例子里是 00 00</param>
        /// <param name="writeValue">“写入值”文本框里的文字，1 是通，0 是断；多个值用空格隔开，如 "1 0 1 1" 是连着写 4 个线圈</param>
        private void WriteBool(StoreArea storeArea, byte slaveId, ushort start, string writeValue)
        {
            // 把 writeValue 里的文字变成 bool 数组：文字 "1" 变成只有一项的数组 [true]，文字 "0" 变成 [false]
            // 文字里有空格时按空格分开，"1 0" 变成两项的数组 [true, false]
            bool[] values = BitLib.GetBitArrayFromBitArrayString(writeValue);
            // 先给 wResult 一个失败结果，下面没走到任何写方法时，日志就写这一句的原因
            //（存储区选了“输入线圈1x”“输入寄存器3x”时会走到这里，这两个分支现在还是空的）
            wResult = OperateResult.CreateFailResult("该存储区暂时不支持写入");
            switch (storeArea)//按“存储区”下拉框里选的存储区，决定调哪个写方法
            {
                case StoreArea.输出线圈0x://选的是“输出线圈0x”
                    //单个线圈写入
                    // values.Length 是数组的项数，等于 1 说明写入值里只填了 1 个值
                    if (values.Length == 1)
                    {
                        // values[0] 是数组的第 1 项，就是要写成的通断，例子里是 true
                        // WriteSingleCoil 发 01 05 00 00 FF 00 8C 3A，等从站原样发回来，结果存进 wResult
                        wResult = this.modbus.WriteSingleCoil(start, values[0], slaveId);
                    }
                    //多个线圈写入
                    else
                    {
                        // values 是数组里所有的通断值，例子里是 [true, false, true, true]
                        // WriteMultipleCoils 发 01 0F 00 00 00 04 01 0D FF 53，等从站把前 6 个字节发回来，结果存进 wResult
                        wResult = this.modbus.WriteMultipleCoils(start, values, slaveId);
                    }
                    break;
                case StoreArea.输入线圈1x:
                    break;
                case StoreArea.输入寄存器3x:
                    break;
                case StoreArea.保持型寄存器4x://选的是“保持型寄存器4x”，写的是寄存器里的某一位
                    //单个位写入
                    if (values.Length == 1)
                    {
                        // 这时“读取数量”框填的是位序号，start + "." + count 把 0 和 3 拼成 "0.3"：0 号寄存器的第 3 位
                        // WriteRegisterBit 先读出 0 号寄存器（发 01 03 00 00 00 01 84 0A，收 01 03 02 00 01 79 84），
                        // 把 00 01 的第 3 位改成 1 变成 00 09，再写回去（发 01 06 00 00 00 09 49 CC），结果存进 wResult
                        wResult = this.modbus.WriteRegisterBit(start + "." + count, values[0], this.dataFormat == DataFormat.ABCD || this.dataFormat == DataFormat.CDAB, slaveId);
                    }
                    //多个位写入
                    else
                    {
                        // 写入值填了不止 1 个数就走这里，不发报文
                        wResult = OperateResult.CreateFailResult("寄存器位写入只支持单个写入");
                    }
                    break;
                default://选的是上面没列到的存储区
                    // 不发命令，直接做一个失败的结果，失败原因就是引号里这句话
                    wResult = OperateResult.CreateFailResult("暂不支持该存储区");
                    break;
            }

            if (wResult.IsSuccess)//写入成功，从站原样发回了请求
            {
                AddLog(0, "写入成功");//0 用信息图标
            }
            else//写入没成，wResult.Message 是失败原因
            {
                AddLog(1, "写入失败：" + wResult.Message);//1 用警告图标
            }
        }

        /// <summary>
        /// 写寄存器：写入值里填几个数就写几个寄存器（填 1 个数发 06 写单个，填几个数发 10 写多个），结果写进日志列表
        /// 例：从站地址 1、起始地址 0、写入值 524，调用 WriteShort(storeArea, 1, 0, "524")，把从站的 0 号寄存器写成 524：
        ///   发 01 06 00 00 02 0C 88 AF
        ///      01     从站地址：1 号从站
        ///      06     功能码：写一个保持型寄存器
        ///      00 00  要写的是 0 号寄存器（00 是高字节，后面那个 00 是低字节）
        ///      02 0C  要写成的值：524 写成 2 个字节（02 是高字节，0C 是低字节，02 0C 就是十进制的 524）
        ///      88 AF  校验码
        ///   收 01 06 00 00 02 0C 88 AF（从站把这 8 个字节原样发回来，表示写好了）
        ///   日志写“写入成功”
        /// 写入值填 -100，发的是 01 06 00 00 FF 9C C8 53，从站的 0 号寄存器写成 -100。
        /// 写入值填 "1 2"，调用 WriteShort(storeArea, 1, 0, "1 2")，把从站的 0、1 号两个寄存器写成 1、2：
        ///   发 01 10 00 00 00 02 04 00 01 00 02 23 AE
        ///      01     从站地址：1 号从站
        ///      10     功能码：写多个保持型寄存器
        ///      00 00  要写的是从 0 号寄存器开始（00 是高字节，后面那个 00 是低字节）
        ///      00 02  要写的寄存器个数：2 个（0 号和 1 号）
        ///      04     要写的数据一共 4 个字节（每个寄存器 2 个字节，2 个寄存器就是 4 个）
        ///      00 01  0 号寄存器要写成的值：1（一个寄存器的值占 2 个字节，高字节 00 在前，低字节 01 在后）
        ///      00 02  1 号寄存器要写成的值：2
        ///      23 AE  校验码
        ///   收 01 10 00 00 00 02 41 C8（从站把请求的前 6 个字节原样发回来，后面 2 个是校验码，表示写好了）
        ///   日志写“写入成功”
        /// 写入值填的不是 -32768~32767 里的整数时（如 50000、abc），不发送报文，日志写“写入失败：数据转换失败：……”
        /// </summary>
        /// <param name="storeArea">存储区，只支持“保持型寄存器4x”，选别的会在日志里写“写入失败：暂不支持该存储区”</param>
        /// <param name="slaveId">从站地址，发出去的报文的第 1 个字节，例子里是 01</param>
        /// <param name="start">要写的第一个寄存器的寄存器号，后面的寄存器号接着它往上数，报文的第 2、3 个字节，例子里是 00 00，即 0 号寄存器</param>
        /// <param name="writeValue">“写入值”文本框里的文字，是要写成的数，范围是 -32768~32767，如 "524"。填几个数就写几个寄存器，数之间用空格隔开，如 "1 2"</param>
        private void WriteShort(StoreArea storeArea, byte slaveId, ushort start, string writeValue)
        {
            // values 是 writeValue 里的文字按空格分开后变成的 short 数组：文字 "524" 变成只有一项的数组 [524]，文字 "-100 524" 变成两项的数组 [-100, 524]
            // 文字不是 -32768~32767 里的整数时（如 50000、abc），类库会报错“数据转换失败：……”
            short[] values;
            try
            {
                values = ShortLib.GetShortArrayFromString(writeValue);
            }
            catch (Exception ex)//类库报的错存在 ex 里，ex.Message 是报错的文字
            {
                // 写入值不是 Short 能装的数，不发送报文，把类库报错的原因写进日志列表
                AddLog(1, "写入失败：" + ex.Message);//1 用警告图标
                return;//结束这个方法
            }
            switch (storeArea)//按“存储区”下拉框里选的存储区，决定调哪个写方法
            {
                case StoreArea.保持型寄存器4x://选的是“保持型寄存器4x”
                    //单个寄存器
                    // values.Length 是数组的项数，等于 1 说明写入值里只填了 1 个数
                    if (values.Length == 1)
                    {
                        // values[0] 是要写成的数，例子里是 524
                        // GetByteArrayFromShort 把 524 变成 2 个字节 02 0C，按“大小端”下拉框选的 ABCD 排，高字节 02 在前
                        // WriteSingleRegister 发 01 06 00 00 02 0C 88 AF，等从站原样发回来，结果存进 wResult
                        wResult = this.modbus.WriteSingleRegister(start, ByteArrayLib.GetByteArrayFromShort(values[0], this.dataFormat), slaveId);
                    }
                    //多个寄存器
                    else
                    {
                        // GetByteArrayFromShortArray 把 [1, 2] 变成 4 个字节 00 01 00 02，每个数 2 个字节，按“大小端”下拉框选的 ABCD 排，高字节 00 在前
                        // WriteMultipleRegisters 发 01 10 00 00 00 02 04 00 01 00 02 23 AE，结果存进 wResult
                        wResult = this.modbus.WriteMultipleRegisters(start, ByteArrayLib.GetByteArrayFromShortArray(values, this.dataFormat), slaveId);
                    }
                    break;
                default://选的是上面没列到的存储区
                    // 不发命令，直接做一个失败的结果，失败原因就是引号里这句话
                    wResult = OperateResult.CreateFailResult("暂不支持该存储区");
                    break;
            }

            if (wResult.IsSuccess)//写入成功，从站原样发回了请求
            {
                AddLog(0, "写入成功");//0 用信息图标
            }
            else//写入没成，wResult.Message 是失败原因
            {
                AddLog(1, "写入失败：" + wResult.Message);//1 用警告图标
            }
        }

        /// <summary>
        /// 写寄存器（UShort）：写入值里填几个数就写几个寄存器，走“写多个寄存器”，结果写进日志列表
        /// 例：从站地址 1、起始地址 0、写入值 524，调用 WriteUShort(storeArea, 1, 0, "524")，把从站的 0 号寄存器写成 524：
        ///   发 01 10 00 00 00 01 02 02 0C A7 35
        ///      01     从站地址：1 号从站
        ///      10     功能码：写多个保持型寄存器（填 1 个数也走这个功能码，和 WriteShort 填 1 个数发 06 不一样）
        ///      00 00  要写的是从 0 号寄存器开始（00 是高字节，后面那个 00 是低字节）
        ///      00 01  要写的寄存器个数：1 个（0 号）
        ///      02     要写的数据一共 2 个字节（1 个寄存器 2 个字节）
        ///      02 0C  0 号寄存器要写成的值：524 写成 2 个字节
        ///      A7 35  校验码
        ///   收 01 10 00 00 00 01 01 C9（从站把请求的前 6 个字节原样发回来，后面 2 个是校验码，表示写好了）
        ///   日志写“写入成功”
        /// 写入值填的不是 0~65535 里的整数时（如 -1、abc），不发送报文，日志写“写入失败：数据转换失败：……”
        /// </summary>
        /// <param name="storeArea">存储区，只支持“保持型寄存器4x”，选别的会在日志里写“写入失败：暂不支持该存储区”</param>
        /// <param name="slaveId">从站地址，发出去的报文的第 1 个字节，例子里是 01</param>
        /// <param name="start">要写的第一个寄存器的寄存器号，后面的寄存器号接着它往上数，报文的第 2、3 个字节，例子里是 00 00，即 0 号寄存器</param>
        /// <param name="writeValue">“写入值”文本框里的文字，是要写成的数，范围是 0~65535，如 "524"。填几个数就写几个寄存器，数之间用空格隔开，如 "1 2"</param>
        private void WriteUShort(StoreArea storeArea, byte slaveId, ushort start, string writeValue)
        {
            // values 是 writeValue 里的文字按空格分开后变成的 ushort 数组：文字 "524" 变成只有一项的数组 [524]，文字 "1 2" 变成两项的数组 [1, 2]
            // 文字不是 0~65535 里的整数时（如 -1、abc），类库会报错“数据转换失败：……”
            ushort[] values;
            try
            {
                values = UShortLib.GetUShortArrayFromString(writeValue);
            }
            catch (Exception ex)//类库报的错存在 ex 里，ex.Message 是报错的文字
            {
                // 写入值不是 UShort 能装的数，不发送报文，把类库报错的原因写进日志列表
                AddLog(1, "写入失败：" + ex.Message);//1 用警告图标
                return;//结束这个方法
            }
            switch (storeArea)//按“存储区”下拉框里选的存储区，决定调哪个写方法
            {
                case StoreArea.保持型寄存器4x://选的是“保持型寄存器4x”
                    // GetByteArrayFromUShortArray 把 [524] 变成 2 个字节 02 0C，每个数 2 个字节，按“大小端”下拉框选的 ABCD 排，高字节 02 在前
                    // WriteMultipleRegisters 发 01 10 00 00 00 01 02 02 0C A7 35，结果存进 wResult
                    wResult = this.modbus.WriteMultipleRegisters(start, ByteArrayLib.GetByteArrayFromUShortArray(values, this.dataFormat), slaveId);
                    break;
                default://选的是上面没列到的存储区
                    // 不发命令，直接做一个失败的结果，失败原因就是引号里这句话
                    wResult = OperateResult.CreateFailResult("暂不支持该存储区");
                    break;
            }

            if (wResult.IsSuccess)//写入成功，从站原样发回了请求
            {
                AddLog(0, "写入成功");//0 用信息图标
            }
            else//写入没成，wResult.Message 是失败原因
            {
                AddLog(1, "写入失败：" + wResult.Message);//1 用警告图标
            }
        }

        /// <summary>
        /// 写寄存器（Int）：1 个 Int 数占 2 个寄存器（4 个字节），写入值里填几个数就写 2 倍个寄存器，结果写进日志列表
        /// 例：从站地址 1、起始地址 0、写入值 524，调用 WriteInt(storeArea, 1, 0, "524")，把从站的 0、1 号两个寄存器写成 524：
        ///   发 01 10 00 00 00 02 04 00 00 02 0C F2 CA
        ///      01     从站地址：1 号从站
        ///      10     功能码：写多个保持型寄存器
        ///      00 00  要写的是从 0 号寄存器开始（00 是高字节，后面那个 00 是低字节）
        ///      00 02  要写的寄存器个数：2 个（1 个 Int 数是 4 个字节，正好占 2 个寄存器）
        ///      04     要写的数据一共 4 个字节
        ///      00 00  524 这个数 4 个字节里的头 2 个字节（高 16 位），填进 0 号寄存器
        ///      02 0C  524 这个数 4 个字节里的后 2 个字节（低 16 位），填进 1 号寄存器
        ///      F2 CA  校验码
        ///   收 01 10 00 00 00 02 41 C8（从站把请求的前 6 个字节原样发回来，后面 2 个是校验码，表示写好了）
        ///   日志写“写入成功”
        /// 写入值填 -100，发的是 01 10 00 00 00 02 04 FF FF FF 9C B2 12，从站的 0、1 号寄存器写成 65535、65436（-100 的 4 个字节 FF FF FF 9C 拆成两半）。
        /// 写入值填的不是 -2147483648~2147483647 里的整数时（如 99999999999、abc），不发送报文，日志写“写入失败：数据转换失败：……”
        /// </summary>
        /// <param name="storeArea">存储区，只支持“保持型寄存器4x”，选别的会在日志里写“写入失败：暂不支持该存储区”</param>
        /// <param name="slaveId">从站地址，发出去的报文的第 1 个字节，例子里是 01</param>
        /// <param name="start">要写的第一个寄存器的寄存器号，后面的寄存器号接着它往上数，报文的第 2、3 个字节，例子里是 00 00，即 0 号寄存器</param>
        /// <param name="writeValue">“写入值”文本框里的文字，是要写成的数，范围是 -2147483648~2147483647，如 "524"。填几个数就写几组寄存器（1 个数占 2 个寄存器），数之间用空格隔开</param>
        private void WriteInt(StoreArea storeArea, byte slaveId, ushort start, string writeValue)
        {
            // values 是 writeValue 里的文字按空格分开后变成的 int 数组：文字 "524" 变成只有一项的数组 [524]，文字 "1 2" 变成两项的数组 [1, 2]
            // 文字不是 -2147483648~2147483647 里的整数时（如 99999999999、abc），类库会报错“数据转换失败：……”
            int[] values;
            try
            {
                values = IntLib.GetIntArrayFromString(writeValue);
            }
            catch (Exception ex)//类库报的错存在 ex 里，ex.Message 是报错的文字
            {
                // 写入值不是 Int 能装的数，不发送报文，把类库报错的原因写进日志列表
                AddLog(1, "写入失败：" + ex.Message);//1 用警告图标
                return;//结束这个方法
            }
            switch (storeArea)//按“存储区”下拉框里选的存储区，决定调哪个写方法
            {
                case StoreArea.保持型寄存器4x://选的是“保持型寄存器4x”
                    // GetByteArrayFromIntArray 把 [524] 变成 4 个字节 00 00 02 0C，每个数 4 个字节，按“大小端”下拉框选的 ABCD 排，最高字节 00 在前
                    // WriteMultipleRegisters 发 01 10 00 00 00 02 04 00 00 02 0C F2 CA，结果存进 wResult
                    wResult = this.modbus.WriteMultipleRegisters(start, ByteArrayLib.GetByteArrayFromIntArray(values, this.dataFormat), slaveId);
                    break;
                default://选的是上面没列到的存储区
                    // 不发命令，直接做一个失败的结果，失败原因就是引号里这句话
                    wResult = OperateResult.CreateFailResult("暂不支持该存储区");
                    break;
            }

            if (wResult.IsSuccess)//写入成功，从站原样发回了请求
            {
                AddLog(0, "写入成功");//0 用信息图标
            }
            else//写入没成，wResult.Message 是失败原因
            {
                AddLog(1, "写入失败：" + wResult.Message);//1 用警告图标
            }
        }

        /// <summary>
        /// 写寄存器（UInt）：1 个 UInt 数占 2 个寄存器（4 个字节），写入值里填几个数就写 2 倍个寄存器，结果写进日志列表
        /// 例：从站地址 1、起始地址 0、写入值 524，调用 WriteUInt(storeArea, 1, 0, "524")，把从站的 0、1 号两个寄存器写成 524：
        ///   发 01 10 00 00 00 02 04 00 00 02 0C F2 CA（UInt 和 Int 装的都是 4 个字节，524 的字节一样，只有能填的范围不同）
        ///      01     从站地址：1 号从站
        ///      10     功能码：写多个保持型寄存器
        ///      00 00  要写的是从 0 号寄存器开始（00 是高字节，后面那个 00 是低字节）
        ///      00 02  要写的寄存器个数：2 个（1 个 UInt 数是 4 个字节，正好占 2 个寄存器）
        ///      04     要写的数据一共 4 个字节
        ///      00 00  524 这个数 4 个字节里的头 2 个字节（高 16 位），填进 0 号寄存器
        ///      02 0C  524 这个数 4 个字节里的后 2 个字节（低 16 位），填进 1 号寄存器
        ///      F2 CA  校验码
        ///   收 01 10 00 00 00 02 41 C8（从站把请求的前 6 个字节原样发回来，后面 2 个是校验码，表示写好了）
        ///   日志写“写入成功”
        /// 写入值填的不是 0~4294967295 里的整数时（如 -1、abc），不发送报文，日志写“写入失败：数据转换失败：……”
        /// </summary>
        /// <param name="storeArea">存储区，只支持“保持型寄存器4x”，选别的会在日志里写“写入失败：暂不支持该存储区”</param>
        /// <param name="slaveId">从站地址，发出去的报文的第 1 个字节，例子里是 01</param>
        /// <param name="start">要写的第一个寄存器的寄存器号，后面的寄存器号接着它往上数，报文的第 2、3 个字节，例子里是 00 00，即 0 号寄存器</param>
        /// <param name="writeValue">“写入值”文本框里的文字，是要写成的数，范围是 0~4294967295，如 "524"。填几个数就写几组寄存器（1 个数占 2 个寄存器），数之间用空格隔开</param>
        private void WriteUInt(StoreArea storeArea, byte slaveId, ushort start, string writeValue)
        {
            // values 是 writeValue 里的文字按空格分开后变成的 uint 数组：文字 "524" 变成只有一项的数组 [524]，文字 "1 2" 变成两项的数组 [1, 2]
            // 文字不是 0~4294967295 里的整数时（如 -1、abc），类库会报错“数据转换失败：……”
            uint[] values;
            try
            {
                values = UIntLib.GetUIntArrayFromString(writeValue);
            }
            catch (Exception ex)//类库报的错存在 ex 里，ex.Message 是报错的文字
            {
                // 写入值不是 UInt 能装的数，不发送报文，把类库报错的原因写进日志列表
                AddLog(1, "写入失败：" + ex.Message);//1 用警告图标
                return;//结束这个方法
            }
            switch (storeArea)//按“存储区”下拉框里选的存储区，决定调哪个写方法
            {
                case StoreArea.保持型寄存器4x://选的是“保持型寄存器4x”
                    // GetByteArrayFromUIntArray 把 [524] 变成 4 个字节 00 00 02 0C，每个数 4 个字节，按“大小端”下拉框选的 ABCD 排，最高字节 00 在前
                    // WriteMultipleRegisters 发 01 10 00 00 00 02 04 00 00 02 0C F2 CA，结果存进 wResult
                    wResult = this.modbus.WriteMultipleRegisters(start, ByteArrayLib.GetByteArrayFromUIntArray(values, this.dataFormat), slaveId);
                    break;
                default://选的是上面没列到的存储区
                    // 不发命令，直接做一个失败的结果，失败原因就是引号里这句话
                    wResult = OperateResult.CreateFailResult("暂不支持该存储区");
                    break;
            }

            if (wResult.IsSuccess)//写入成功，从站原样发回了请求
            {
                AddLog(0, "写入成功");//0 用信息图标
            }
            else//写入没成，wResult.Message 是失败原因
            {
                AddLog(1, "写入失败：" + wResult.Message);//1 用警告图标
            }
        }

        /// <summary>
        /// 写寄存器（Float）：1 个 Float 数占 2 个寄存器（4 个字节），写入值里填几个数就写 2 倍个寄存器，结果写进日志列表
        /// 例：从站地址 1、起始地址 0、写入值 524，调用 WriteFloat(storeArea, 1, 0, "524")，把从站的 0、1 号两个寄存器写成 524.0：
        ///   发 01 10 00 00 00 02 04 44 03 00 00 17 5F
        ///      01     从站地址：1 号从站
        ///      10     功能码：写多个保持型寄存器
        ///      00 00  要写的是从 0 号寄存器开始（00 是高字节，后面那个 00 是低字节）
        ///      00 02  要写的寄存器个数：2 个（1 个 Float 数是 4 个字节，正好占 2 个寄存器）
        ///      04     要写的数据一共 4 个字节
        ///      44 03  524.0 这个数按 Float 的规矩变成的 4 个字节里的头 2 个，填进 0 号寄存器
        ///      00 00  524.0 这个数 4 个字节里的后 2 个，填进 1 号寄存器
        ///      17 DD  校验码
        ///   收 01 10 00 00 00 02 41 C8（从站把请求的前 6 个字节原样发回来，后面 2 个是校验码，表示写好了）
        ///   日志写“写入成功”
        /// 写入值填的不是数时（如 abc），不发送报文，日志写“写入失败：数据转换失败：……”
        /// </summary>
        /// <param name="storeArea">存储区，只支持“保持型寄存器4x”，选别的会在日志里写“写入失败：暂不支持该存储区”</param>
        /// <param name="slaveId">从站地址，发出去的报文的第 1 个字节，例子里是 01</param>
        /// <param name="start">要写的第一个寄存器的寄存器号，后面的寄存器号接着它往上数，报文的第 2、3 个字节，例子里是 00 00，即 0 号寄存器</param>
        /// <param name="writeValue">“写入值”文本框里的文字，是要写成的数，可以带小数，如 "524"。填几个数就写几组寄存器（1 个数占 2 个寄存器），数之间用空格隔开</param>
        private void WriteFloat(StoreArea storeArea, byte slaveId, ushort start, string writeValue)
        {
            // values 是 writeValue 里的文字按空格分开后变成的 float 数组：文字 "524" 变成只有一项的数组 [524]，文字 "1.1 2.2" 变成两项的数组 [1.1, 2.2]
            // 文字不是数时（如 abc），类库会报错“数据转换失败：……”
            float[] values;
            try
            {
                values = FloatLib.GetFloatArrayFromString(writeValue);
            }
            catch (Exception ex)//类库报的错存在 ex 里，ex.Message 是报错的文字
            {
                // 写入值不是 Float 能装的数，不发送报文，把类库报错的原因写进日志列表
                AddLog(1, "写入失败：" + ex.Message);//1 用警告图标
                return;//结束这个方法
            }
            switch (storeArea)//按“存储区”下拉框里选的存储区，决定调哪个写方法
            {
                case StoreArea.保持型寄存器4x://选的是“保持型寄存器4x”
                    // GetByteArrayFromFloatArray 把 [524] 变成 4 个字节 44 03 00 00，每个数 4 个字节，按“大小端”下拉框选的 ABCD 排，最高字节 44 在前
                    // WriteMultipleRegisters 发 01 10 00 00 00 02 04 44 03 00 00 17 5F，结果存进 wResult
                    wResult = this.modbus.WriteMultipleRegisters(start, ByteArrayLib.GetByteArrayFromFloatArray(values, this.dataFormat), slaveId);
                    break;
                default://选的是上面没列到的存储区
                    // 不发命令，直接做一个失败的结果，失败原因就是引号里这句话
                    wResult = OperateResult.CreateFailResult("暂不支持该存储区");
                    break;
            }

            if (wResult.IsSuccess)//写入成功，从站原样发回了请求
            {
                AddLog(0, "写入成功");//0 用信息图标
            }
            else//写入没成，wResult.Message 是失败原因
            {
                AddLog(1, "写入失败：" + wResult.Message);//1 用警告图标
            }
        }


        /// <summary>
        /// 通用验证方法
        /// </summary>
        /// <returns></returns>
        private bool CommonVerify()
        {
            if (isConnected==false)//串口没打开
            {
                AddLog(1, "请检查是否已经打开串口");//1 用警告图标
                return false;//返回 false，这一行后面的检查不做了
            }

            // 把“从站地址”文本框里的文字变成数字，存进 slaveId；变不成数字时 TryParse 返回 false
            if (!byte.TryParse(this.txt_SlaveId.Text,out slaveId))
            {
                AddLog(1, "请检查站址地址是否为有效的无符号类型");//1 用警告图标
                return false;
            }

            // 把“起始地址”文本框里的文字变成数字，存进 start
            if (!ushort.TryParse(this.txt_Start.Text, out start))
            {
                AddLog(1, "请检查起始地址是否为有效的无符号整型");//1 用警告图标
                return false;
            }

            // 把“读取数量”文本框里的文字变成数字，存进 count
            if (!ushort.TryParse(this.txt_Count.Text, out count))
            {
                AddLog(1, "请检查读取数量是否为有效的无符号整型");//1 用警告图标
                return false;
            }

            // 把三个下拉框里选的文字变回枚举值：数据类型、存储区、大小端。true 表示不管大小写
            dataType = (DataType)Enum.Parse(typeof(DataType), this.cmb_DataType.Text, true);
            storeArea = (StoreArea)Enum.Parse(typeof(StoreArea), this.cmb_StoreArea.Text, true);
            dataFormat = (DataFormat)Enum.Parse(typeof(DataFormat), this.cmb_DataFormat.Text, true);
            return true;//上面的检查都过了，返回 true
        }
    }
}

