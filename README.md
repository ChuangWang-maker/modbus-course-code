# xbd.ModbusPro —— 跟课代码工程（信必达付老师 Modbus 课 · 第 3~4 章）

用 Visual Studio 2022 Community 双击 `xbd.ModbusPro.sln` 打开，对着每节笔记看代码。

## 三个项目

| 项目 | 是什么 | 现在有什么 |
|------|--------|-----------|
| **xbd.ModbusPro** | 主程序（WinForms 界面） | FrmModbusRTU（4.1 界面、4.2 串口打开关闭、4.3 读线圈、4.4 读寄存器（Short）、4.5 写单个线圈、4.6 写多个线圈、4.7 写单个寄存器（Short）、4.8 写多个寄存器（Short/UShort/Int/UInt/Float）、4.9 写寄存器位（Bool + 保持型寄存器）已写好） |
| **xbd.ModbusLib** | 通信类库（学的东西都在这） | 3.3 起分了 4 个文件夹：`Base\SerialBase.cs`（Open/Close/SendAndReceive）、`Helper\SimpleHybirdLock.cs`（收发锁）、`Interface\IModbusRW.cs`（8 个读写方法的接口）、`Library\ModbusRTU.cs`（实现类：8 个接口方法全部填好——4 个读 + 4 个写；另加一个接口里没有的 `WriteRegisterBit`。没有占位桩了） |
| **xbd.DataConvertLib** | 老师提供的现成数据转换库 | `OperateResult` 等 17 个类 |
| **xbd.MultiSlavePro** | 第 5 章一主多从的新程序（第 4 章的测试软件继续留着） | FrmMain（5.6 界面：三台从站各一栏；5.7 轮询读取：打开窗体自动连串口，后台线程按 1→2→10 号从站挨个读，灯和数值实时刷新） |

依赖方向：ModbusPro →（以后）→ ModbusLib → DataConvertLib（项目引用已配好）。

## 进度（每讲一课更新一节）

- ✅ 3.1 SerialBase 串口打开关闭
- ✅ 3.2 SendAndReceive 通用方法（`SerialBase.cs` 里最大的一个方法，收发全走它）
- ✅ 3.3 IModbusRW 读写接口实现（接口立规矩 8 个方法；`ModbusRTU.cs` 认领接口）
- ✅ 3.4 读取输出输入线圈方法编写（填前两个桩：`ReadCoils` 01 + `ReadInputs` 02；CRC 校验四件套拷进类底部）
- ✅ 3.5 读取输出输入寄存器方法编写（`ReadHoldingRegisters` 03 + `ReadInputRegisters` 04：整段复制读线圈方法，改四处——功能码、`byteLength = length * 2`、直接返回 data、`<bool[]>` 改 `<byte[]>`）
- ✅ 3.6 写入单输出线圈方法编写（`WriteSingleCoil` 05：后三步换成"长度 = 请求长度、CRC、`GetByteArrayEquals` 比对应答是否照抄请求"，返回不带尖括号的 `OperateResult`）
- ✅ 3.7 写入单输出寄存器方法编写（`WriteSingleRegister` 06：复制 05 的代码，改功能码、写入值换成 `AddRange(value)`；方法开头新增入参检查——`value` 必须正好 2 字节）
- ✅ 3.8 写入多输出线圈方法编写（`WriteMultipleCoils` 0F：`bool[]` 先打包成字节，请求 9 + N 字节、应答固定 8 字节，第五步只比前 6 字节）
- ✅ 3.9 写入多输出寄存器方法编写（`WriteMultipleRegisters` 10：复制 0F，去掉打包、数量 = `values.Length / 2`；开头新增入参检查——长度必须是 2 的倍数）
- ✅ 3.10 写入寄存器某个位方法编写（`WriteRegisterBit`：不在接口里。读寄存器 → 用 `SetbitValue` 改那一位 → 写回；地址写成 `"寄存器.位"`）

**第 3 章全部完成。** 下一章：4.x ModbusRTU 通信测试软件开发（WinForms 界面）
- ✅ 4.1 ModbusRTU软件UI界面设计（主程序窗体 `Form1` 改名 `FrmModbusRTU`：`FrmModbusRTU.cs` + `FrmModbusRTU.Designer.cs`。两个分组"通信参数""读写测试"，共 14 个输入控件、4 个按钮、1 个消息列表 `lst_Info`。这一课只有界面，还没有任何按钮代码）
- ✅ 4.2 通信参数初始化及串口连接（`FrmModbusRTU.cs`：字段 `slaveId/start/count/modbus/isConnected`，`InitParam()` 给下拉框填选项，`btn_Open_Click`、`btn_Close_Click`、`AddLog()`。主程序工程已引用 ModbusLib 和 DataConvertLib）
- ✅ 4.3 读取输入输出线圈方法测试（`FrmModbusRTU.cs` 新增三个方法：`btn_ReadData_Click`（点“读取数据”时执行）、`CommonVerify()`（点读取先做 4 项检查：串口开了没、“从站地址”是不是 0~255、“起始地址”和“读取数量”是不是 0~65535，合格才把三个下拉框的文字换成枚举值）、`ReadBool()`（存储区是输出线圈就调 `ReadCoils`，是输入线圈就调 `ReadInputs`，是寄存器就写“暂时不支持该存储区”；成功把每个线圈的 True/False 用空格隔开写进日志）。另外加了 4 个字段 `dataType/storeArea/dataFormat/rcResult`，`InitParam()` 里加了“数据类型”下拉框的 13 个选项）
- ✅ 4.4 读取输入输出寄存器方法测试（`FrmModbusRTU.cs` 新增 `rrResult` 字段和 `ReadShort()` 方法，“数据类型”选 Short 时调它：输入寄存器3x→`ReadInputRegisters`（04），保持型寄存器4x→`ReadHoldingRegisters`（03），选线圈→“暂时不支持该存储区”；读到的字节用 `ShortLib.GetShortArrayFromByteArray(字节, dataFormat)` 按“大小端”下拉框拼成 short 再写进日志）

**第 4 章（做到哪记到哪）**

> ⚠️ 4.2 对照视频改过三个名字：`txt_StartAddr`→`txt_Start`、`txt_Length`→`txt_Count`、`txt_Data`→`txt_Write`，其余和视频一致。
> ⚠️ 4.2 有三处视频里没拍到，是我按上下文补的：① 已打开时再点“打开串口”的提示文字（我写“串口已经打开”）；② 打开失败时走 `else`，日志写“串口打开失败：”加失败原因；③ `var result = modbus.Open(...)` 这一行接返回值的那半句。`StoreArea` 四个选项用的是中文名（输出线圈0x 等），和视频里看到的样子一致，但视频字太小，不保证逐字相同。日志第 1 列的小图标用素材文件夹的 `image`：`imageList1` 里 0 是 info.ico、1 是 warning.ico、2 是 error.ico。这个顺序视频里没看清，是我定的。
> ⚠️ 4.3 按钮在工程里叫 `btn_ReadData`（4.1 时起的名），视频里双击生成的方法叫 `btn_Read_Click`；我写成了 `btn_ReadData_Click`，只差名字。
> ⚠️ 4.3 `switch (dataType)` 里除了 Bool 以外的 11 个 `case`（Short、UShort、Int、UInt、Float、Double、Long、ULong、String、ByteArray、HexString）现在是空的，视频里就是这样，后面几课再填。
> ⚠️ 4.3 视频里第二条提示是“请检查热址地址是否为有效的无符号类型”，“热址”是老师打错的字，我写成了“站址”。第三条是“读取数量”还是别的，视频字小看不清，我按“读取数量”写的。
> ⚠️ 4.3 老师代码原样保留的一个现象：存储区选了寄存器时，日志会出两行——“读取失败，暂时不支持该存储区”和“读取失败：读取失败，暂时不支持该存储区”。第一行是 `default` 里写的，第二行是后面 `else` 里把失败原因又拼了一遍。实测确认是这样，要不要去掉第一行由你定。
> ⚠️ 4.4 改了一个 4.2 起的名字：存储区第 4 项原来是“输出寄存器4x”，视频里老师用的是“**保持型寄存器4x**”，已改成和视频一致（`StoreArea` 枚举和两处注释）。
> ⚠️ 4.4 `ReadShort` 的 `default` 里老师只做了失败结果、没有单独写日志，所以选线圈时日志只有一行“读取失败：暂时不支持该存储区”。这和 4.3 的 `ReadBool`（出两行）不一样，是视频里的差别，照视频写的。
> ⚠️ 4.4 视频后半段（约 4 分半起）是在装虚拟串口软件 VSPD、用 Modbus Slave 模拟从站来测试，这部分不涉及代码。视频最后十几秒老师开始写 `ReadInt`，那是下一课的内容，没有写进工程。
- ✅ 4.5 写入单输出线圈方法测试（`FrmModbusRTU.cs` 新增 `wResult` 字段和两个方法：`btn_WriteData_Click`（点“写入数据”时执行，还是先过 `CommonVerify()` 那 4 项检查，再取“写入值”文本框的文字）、`WriteBool()`（“数据类型”选 Bool 时调它，只管“输出线圈0x”：写入值只有 1 个值时调 `WriteSingleCoil`（05），写入值是 1 写通、0 写断；成功日志写“写入成功”）。`FrmModbusRTU.Designer.cs` 加了一行，把“写入数据”按钮接到 `btn_WriteData_Click`）
> ⚠️ 4.5 视频里 `WriteBool` 的另外 3 个存储区分支是空的，而且方法里第一次给 `wResult` 赋值只有“输出线圈0x”那一个分支。照抄的话，存储区选别的再点写入，`wResult` 里留着的是**上一次**写入的结果，日志会写一条和这次无关的提示。我在 `switch` 前加了一行 `wResult = OperateResult.CreateFailResult("该存储区暂时不支持写入");`，这种情况日志写“写入失败：该存储区暂时不支持写入”。后面几课把那几个分支填上后，这一行就够不着了。
> ⚠️ 4.5 视频里“单个线圈写入”的 `else`（写入值不止 1 个值时）也是空的，老师写了注释“多个线圈写入”，代码留到下一课。我临时加了一行 `wResult = OperateResult.CreateFailResult("暂时不支持写入多个线圈");`，4.6 课换成了老师的代码。
- ✅ 4.6 写入多输出线圈方法测试（`FrmModbusRTU.cs` 的 `WriteBool()` 里，“多个线圈写入”的 `else` 换成老师写的一行：`wResult = this.modbus.WriteMultipleCoils(start, values, slaveId);`。写入值里用空格隔开填多个值（如 `1 0 1 1`）时走这一行，调 0F 功能码一次写多个线圈。这一课视频里只改了这一处，存储区的另外 3 个分支还是空的）
> ⚠️ 4.6 写入值填 `1 0 1 1`，`values` 是 4 项的数组，发 `01 0F 00 00 00 04 01 0D FF 53`（10 个字节）：第 7 个字节 `01` 是后面数据的字节数，第 8 个字节 `0D` 就是 4 个线圈装的值。应答是 `01 0F 00 00 00 04 54 08`（8 个字节），从站只把前 6 个字节发回来，不再回传写入的数据。这两个校验码是用类库自己的 `CRC16` 算出来核对的。
> ⚠️ 4.6 `WriteBool` 方法头的说明补了写多个线圈的例子，`writeValue` 参数说明补了“多个值用空格隔开”。另外改了一处 4.5 写错的注释：`storeArea` 参数说明原来写“选别的会在日志里写‘暂不支持该存储区’”，实际日志写的是“写入失败：该存储区暂时不支持写入”，已改成和实际一致。
> ⚠️ 4.6 **真实串口收发**（程序用 COM30，你的 Modbus Slave 用 COM31 当从站，数据类型选 Bool，存储区选“输出线圈0x”，从站地址 1）：
>   - 起始地址 0，写入值 `1 0 1 1` → 日志“写入成功”，读回 `True False True True`
>   - 起始地址 0，写入值 `0 0 0 0` → 日志“写入成功”，读回 `False False False False`
>   - 起始地址 2，写入值 `1 0 1`（3 个值，不是整字节）→ 日志“写入成功”，读回 `False False True False True`
>   - 只填 `1` → 仍走 4.5 的单个线圈写入，“写入成功”
>   - 存储区选“保持型寄存器4x” → “写入失败：该存储区暂时不支持写入”
>   - 从站地址填 5 → “写入失败：请求超时”
> ⚠️ 4.6 老师代码原样保留的一个现象：**写入值不填、直接点写入，日志也写“写入成功”**。原因是 `GetBitArrayFromBitArrayString("")` 的结果是一项的数组 `[false]`，程序就当成填了 1 个 0，把起始地址那个线圈写成了断。实测确认是这样。**4.7 课老师自己在“写入数据”按钮里加了检查，现在不填写日志“写入失败：写入值不能为空”，见下面 4.7。**
> ⚠️ 4.6 测试时改了你 Slave 里的线圈，没改回去：现在 0~7 号是 `1 0 1 0 1 0 0 0`（测试开始前是 `0 1 1 0 1 0 0 0`）。
- ✅ 4.7 写入单个寄存器方法测试（`FrmModbusRTU.cs`，三处改动：① `btn_WriteData_Click` 里取完写入值后加了一个检查——写入值没填（只填空格也算没填）时日志写“写入失败：写入值不能为空”，不再往下走；② “数据类型”选 Short 时调新方法 `WriteShort()`：存储区是“保持型寄存器4x”、写入值只有 1 个数时调 `WriteSingleRegister`（06 功能码）；③ 另外 10 个没写到的数据类型（UShort、Int 等）原来是空分支，点写入日志一行都不出，我各加了一行临时提示“写入失败：暂不支持该数据类型”）
> ⚠️ 4.7 写入值的文字先过 `ShortLib.GetShortArrayFromString(文字)`，按空格拆成 short 数组，再取第 1 个数 `values[0]`，用 `ByteArrayLib.GetByteArrayFromShort(values[0], dataFormat)` 按“大小端”下拉框变成 2 个字节。
> ⚠️ 4.7 发的报文固定 8 个字节。起始地址 0、写入值 `524`、大小端 ABCD → `01 06 00 00 02 0C 88 AF`：`02 0C` 就是 524，高字节在前。写入值 `-100` → `01 06 00 00 FF 9C C8 53`。从站把这 8 个字节原样发回来。两条校验码用类库自己的 `CRC16` 核对过。
> ⚠️ 4.7 **真实串口收发**（程序用 COM30，你的 Modbus Slave 用 COM31 当从站，从站地址 1，大小端 ABCD）：
>   - 写入值 `524` → “写入成功”，读回 524；`-100` → 读回 -100；`32767` → 读回 32767；`-32768` → 读回 -32768
>   - 起始地址 2、写入值 `7` → “写入成功”，2 号寄存器变成 7
>   - 大小端选 BADC 写 524：发的两个字节是 `0C 02`；再按 BADC 读回是 524，按 ABCD 读回是 3074
>   - 写入值填两个数 `1 2` → “写入失败：暂时不支持写入多个寄存器”
>   - 写入值 `50000` → “写入失败：值不能为 null。参数名: 数据转换失败：值对于 Int16 太大或太小。”；`abc` → “写入失败：值不能为 null。参数名: 数据转换失败：输入字符串的格式不正确。”
>   - 存储区选“输出线圈0x”或“输入寄存器3x” → “写入失败：暂不支持该存储区”
>   - 从站地址填 5 → “写入失败：请求超时”
>   - 点“写入数据”按钮：写入值不填、只填空格 → “写入失败：写入值不能为空”；数据类型选 Int、UShort、Float、HexString → “写入失败：暂不支持该数据类型”
>   - 写线圈没被改坏：数据类型 Bool、写入值 `1` → “写入成功”
> ⚠️ 4.7 **与视频不同（见下面第 5 条）**：视频里 `WriteShort` 没有 `try/catch`。实测写入值填 `50000`、`abc` 时，类库的 `GetShortArrayFromString` 会抛出异常，`WriteShort` 里没有接住它。我在 `WriteShort` 里加了 `try/catch`：类库报错时不发送报文，日志写“写入失败：”加类库报错的话。不运行窗口直接测时，这个异常会从 `WriteShort` 里抛出来；界面上会弹什么我没运行窗口验证。
> ⚠️ 4.7 老师代码原样保留的两个现象：① 写入值填 `50000`、`abc` 时，提示是类库自己的话“值不能为 null。参数名: 数据转换失败：……”，比较绕，要不要换成自己的话由你定；② 视频里 `WriteShort` 的“多个寄存器”分支是空的，空着时写入值填多个数，日志写的是上一次写入的结果。我临时加了一行 `wResult = OperateResult.CreateFailResult("暂时不支持写入多个寄存器");`，4.8 课换成老师的代码。
> ⚠️ 4.7 另外 10 个数据类型的空分支里加的那行提示是我加的，视频里没有；4.8 起讲到哪个类型，就把哪个类型的那行换成调方法。**“读取数据”按钮有同样的情况**：数据类型选 UShort、Int 这些还没写到的类型时，看代码日志也是一行都不出（没运行验证），我没动，要不要加提示由你定。
> ⚠️ 4.7 视频 4 分钟左右看到老师的工程里，“数据类型”的读取部分已经有 `ReadUShort`、`ReadInt`、`ReadUInt`、`ReadFloat` 几个方法（老师是自己课后补的，视频没演示）。本工程目前只有 `ReadBool`、`ReadShort` 两个。
> ⚠️ 4.7 测试时改过你 Slave 里 0 号和 2 号寄存器、0 号线圈，**测试完都写回了**：现在 0~4 号寄存器是 `1 -2 300 0 0`，0~7 号线圈是 `1 0 1 0 1 0 0 0`，和这一课测试开始前一样。
> ⚠️ 4.7 修了 4.6 留下的一个注释错误：`WriteBool` 方法头里 `storeArea` 的说明当时改完没删旧的那行，两行并存，这次单独提交删掉了旧的那行。`WriteBool` 里我 4.5 加的那行临时失败结果（`switch` 前的“该存储区暂时不支持写入”）还在，视频里 `WriteBool` 的“输入线圈1x”“输入寄存器3x”两个分支是空的。
> ⚠️ 4.7 `switch (dataType)` 里除了 Bool、Short 以外的 10 个 `case`，视频里就是这样，后面几课再填。
- ✅ 4.8 写入多个寄存器方法测试（`FrmModbusRTU.cs` 五处改动：① `WriteShort()` 里“多个寄存器”的 `else` 换成老师写的一行：`wResult = this.modbus.WriteMultipleRegisters(start, ByteArrayLib.GetByteArrayFromShortArray(values, this.dataFormat), slaveId);`——写入值填几个数就发 10 功能码一次写几个寄存器（我 4.7 临时加的“暂时不支持写入多个寄存器”那行删掉了）；② 新增 `WriteUShort()`、`WriteInt()`、`WriteUInt()`、`WriteFloat()` 四个方法，结构和 `WriteShort` 一样，只是换成各自的转换方法（如 Int 用 `IntLib.GetIntArrayFromString` + `GetByteArrayFromIntArray`）；③ “数据类型”下拉框选 UShort、Int、UInt、Float 时，按钮 `switch` 里的临时提示换成调这四个方法；④ 剩下 Double 等 6 个 `case` 还是临时提示；⑤ `WriteShort` 方法头的说明补了写多个寄存器的例子）
> ⚠️ 4.8 Short 和另外四个类型有个差别：`WriteShort` 写入值只填 1 个数时发 06（写单个寄存器）；`WriteUShort/WriteInt/WriteUInt/WriteFloat` 不分单个多个，填 1 个数也发 10（写多个寄存器）。这是照视频最终版写的（视频中间 `WriteInt` 曾保留“1 个数走 06”的分支，最后删掉了）。
> ⚠️ 4.8 Int、UInt、Float 的 1 个数占 4 个字节 = 2 个寄存器：写入值填 `524`，Int/UInt 发 `01 10 00 00 00 02 04 00 00 02 0C F2 CA`（524 拆成 `00 00` 和 `02 0C` 两半，0 号寄存器是 0、1 号寄存器是 524）；Float 发 `01 10 00 00 00 02 04 44 03 00 00 17 5F`。Short/UShort 的 1 个数只占 1 个寄存器：写入值 `1 2` 发 `01 10 00 00 00 02 04 00 01 00 02 23 AE`。应答都是 `01 10 00 00 00 数量` 加校验码共 8 个字节，从站不回传写入的数据。校验码用类库自己的 `CRC16` 核对过。
> ⚠️ 4.8 **真实串口收发**（程序用 COM30，你的 Modbus Slave 用 COM31 当从站，从站地址 1，存储区“保持型寄存器4x”，大小端 ABCD）：
>   - Short：写入值 `1 2` → 读回 `1 2`；`1 2 3` → 读回 `1 2 3`；`-100 524` → 读回 `-100 524`；只填 `524` 仍走 06 写单个
>   - Short 大小端选 BADC 写 `1 2`：按 ABCD 读回 `256 512`，按 BADC 读回 `1 2`（读和写要选同一个大小端）
>   - UShort：`524`（1 个数，走 10）→ 读回 524；`1 2 3` → 读回 `1 2 3`；`-1` → “写入失败：……值对于 UInt16 太大或太小。”
>   - Int：`524` → 读回 `0 524`（2 个寄存器）；`-100` → 读回 `-1 -100`（就是 `-100` 的 4 个字节 `FF FF FF 9C` 拆成的两半）；`99999999999` → “写入失败：……值对于 Int32 太大或太小。”
>   - UInt：`524` → 读回 `0 524`；`-1` → “写入失败：……值对于 UInt32 太大或太小。”
>   - Float：`524` → 读回 `17411 0`（`17411` 就是 `44 03`，524.0 按 Float 的 4 个字节 `44 03 00 00` 拆成的两半）；`1.5 -2.5` → 读回 `16320 0 -16352 0`；`abc` → “写入失败：……输入字符串的格式不正确。”
>   - 存储区选“输入寄存器3x” → “写入失败：暂不支持该存储区”；数据类型选 Double → “写入失败：暂不支持该数据类型”
>   - 点“写入数据”按钮：Short 填 `1 2 3`、UShort 填 `4 5`、Int 填 `100`、UInt 填 `200`、Float 填 `7.5` 都“写入成功”并读回正确
> ⚠️ 4.8 四个新方法的 `try/catch` 是我加的，视频里没有（和 4.7 的 `WriteShort` 同一条，见下面“与视频的五处不同”第 5 条）：写入值填不合法的数（如 `abc`、`-1`）时不发送报文，日志写“写入失败：”加类库报错的话。
> ⚠️ 4.8 我写 `WriteFloat` 注释时把 524.0 的字节写错过一次：初稿写成 `43 E3 00 00`，真实串口测试读回 `17411 0` 才发现 524.0 按 Float 是 `44 03 00 00`，注释已改对。类库自己的转换没问题，只是我注释里的例子算错了。
> ⚠️ 4.8 测试时改过你 Slave 里的寄存器，**测试完写回了**：现在 0~4 号寄存器是 `1 -2 300 0 0`，线圈这一课没动（还是 `1 0 1 0 1 0 0 0`）。
- ✅ 4.9 写入寄存器位地址方法测试（`FrmModbusRTU.cs`，`WriteBool()` 里空着的“保持型寄存器4x”分支填上了：写入值只有 1 个数时调类库 3.10 的 `WriteRegisterBit`——先读出寄存器、改掉指定的那一位、再写回去（03 + 06 两条报文）；写入值填多个数时日志写“写入失败：寄存器位写入只支持单个写入”。这时**“读取数量”框当位序号用**（0~15），地址拼成“寄存器号.位序号”。`WriteBool` 方法头的说明补了写寄存器位的例子）
> ⚠️ 4.9 “读取数量”框在这一步换了个用途：存储区选“保持型寄存器4x”、数据类型选 Bool 时，它填的不是数量，是要写的那一位的位序号（0~15）。界面文字没改，视频里也没改。
> ⚠️ 4.9 `WriteRegisterBit` 第 3 个参数工程里写的是 `this.dataFormat == DataFormat.ABCD || this.dataFormat == DataFormat.CDAB`（选 ABCD 或 CDAB 时为 true），照视频抄的。参数名叫 `isLittleEndian`，它的意思和实际效果是反的（见 3.10），拿不准就用默认值。
> ⚠️ 4.9 涉及的报文（校验码用类库自己的 `CRC16` 核对过）：0 号寄存器现在是 1，写第 3 位为 1 → ① 发 `01 03 00 00 00 01 84 0A` 读，收 `01 03 02 00 01 79 84`；② `00 01` 的第 3 位改成 1 变 `00 09`；③ 发 `01 06 00 00 00 09 49 CC` 写回，从站原样发回。
> ⚠️ 4.9 **真实串口收发**（程序用 COM30，你的 Modbus Slave 用 COM31 当从站，从站地址 1，存储区“保持型寄存器4x”，数据类型 Bool）：
>   - 起始地址 0、读取数量 3、写入值 `1` → “写入成功”，读回 0 号寄存器是 `9`（`00 01` 的第 3 位变成 1）；写 `0` → 读回 `1`（改回去了）
>   - 写入值 `1 0` → “写入失败：寄存器位写入只支持单个写入”；读取数量填 16 → “写入失败：位偏移索引必须在0-15之间”
>   - 大小端选 BADC、读取数量 11、写 `1` → 也“写入成功”，读回 `9`（位序号 ≥8 时大小端选 ABCD 还是 BADC 改的都是同一个字节）
>   - 点“写入数据”按钮（起始地址 0、读取数量 3）：写 `1` 读回 `9`、写 `0` 读回 `1`，都正确
> ⚠️ 4.9 测试时改过你 Slave 里的 0 号寄存器，**测试完写回了**：现在 0~4 号寄存器是 `1 -2 300 0 0`，线圈这一课没动（还是 `1 0 1 0 1 0 0 0`）。
> ⚠️ 4.5 `switch (dataType)` 里除了 Bool 以外的 11 个 `case` 还是空的，视频里就是这样。4.7 课时这 10 个空分支各加了一行临时提示，见 4.7；4.8 换掉了 UShort、Int、UInt、Float 四个，剩 Double、Long、ULong、String、ByteArray、HexString 6 个还是临时提示。
> ⚠️ 4.5 按钮在工程里叫 `btn_WriteData`、写入值文本框叫 `txt_Write`（4.1 时起的名），视频里是 `btn_Write` 和 `TXT_Write`，方法名我写成 `btn_WriteData_Click`，只差名字。
> ⚠️ 4.5 实测（不连串口）：写入值 `1`→`[true]`、`0`→`[false]`、`1 0`→`[true, false]`，`true` 也算通，`abc`、`2`、空都当成断；注释里的两条报文校验码核对过：`01 05 00 00 FF 00` 后面是 `8C 3A`，`01 05 00 00 00 00` 后面是 `CD CA`。**真实串口收发**（程序用 COM30，你的 Modbus Slave 用 COM31 当从站）：2 号线圈写 1 后读回“True True True”，写 0 后读回“True True False”，再写 1 读回“True True True”；存储区选“保持型寄存器4x”日志写“写入失败：该存储区暂时不支持写入”，写入值填 `1 0` 写“写入失败：暂时不支持写入多个线圈”，从站地址填 5（没有这个从站）写“写入失败：请求超时”。测试时把你 Slave 里 2 号线圈写成了 1，没改回去。
> ⚠️ 4.5 串口没打开时点写入，日志写“写入失败：未将对象引用设置到对象的实例”，这是类库在串口没开时返回的话，读数据也一样，不是本次新写的代码造成的；正常使用时 `CommonVerify()` 会先拦住。
> ⚠️ 4.4 实测只做了不连串口的部分：选线圈时出一行提示、Bool 分支没被改坏、`00 01 FF FE` 按 ABCD 拼成 `1 -2`。真实读寄存器没测。

- ✅ 5.1~5.5 纯理论/真设备演示课，无代码改动（笔记在笔记文件夹）。
- ✅ 5.6 Modbus一主多从UI界面（新建**第 4 个项目 `xbd.MultiSlavePro`**，加进同一个解决方案；视频里老师是单独建的，放同一仓库方便一起看）：窗体 `Form1` 改名 `FrmMain`，标题"Modbus——一主多从监控界面"，`FixedToolWindow`、启动居中、字体微软雅黑。三个分组框：从站1 IO采集卡（5 个红色指示灯）、从站2 温湿度变送器（湿度值/温度值，数值框 `0.0` 带边框 + 单位 %/℃）、从站3 200smart PLC（进口压力/出口压力 bar、进口温度1/进口温度2 ℃）。这一课只有界面，还没有任何逻辑代码。
  - 视频里目标框架选的 4.6，工程里照旧例用 **4.8**（这台电脑没有 4.6 目标包）。
  - 界面布局（控件位置/大小）照视频大概摆的，数值没逐像素对；控件名沿用视频里的默认名（label1~label23、groupBox1~3），后面 5.7 写轮询代码时以代码里实际用到的名字为准。
- ✅ 5.7 C#实现多从站轮询读取（`xbd.MultiSlavePro` 第一段业务代码）：窗体一打开 `modbus.Open` 连串口，成功就 `Task.Run` 开后台线程跑 `ReadData()`——while 循环里按 1 号（`ReadCoils(0,5,1)`）→ 2 号（`ReadHoldingRegisters(0,2,2)`）→ 10 号（`ReadHoldingRegisters(2,8,10)`）挨个发请求，结果用 `this.Invoke` 填界面：5 盏灯按 Tag 路号涂绿/红、湿度温度取 short ×0.1、PLC 四个浮点从 Content 第 0/4/8/12 字节取 `ToString("f2")`。
  - 控件名 5.7 按视频改了：groupBox1~3 → `gb_Slave1~3`；label7→`lbl_Humidity`、label10→`lbl_Temp`、label13→`lbl_PreIn`、label16→`lbl_PreOut`、label19→`lbl_TempIn1`、label22→`lbl_TempIn2`；5 盏红灯加了 Tag `"0"~"4"`；窗体标题按视频运行画面改成"Modbus——一主多从项目案例"。
  - csproj 加了 xbd.ModbusLib、xbd.DataConvertLib 两个 ProjectReference（老师视频里加的引用）。
  - **与视频两处不同**：①串口名写成 `"COM30"`（老师电脑是 COM3，这台机器虚拟串口对是 COM30↔COM31，代码处有 ⚠️ 注释）；②补了 `cts = new CancellationTokenSource();`——视频没拍到这行，没有它 cts 是 null、循环一跑就崩，代码处有 ⚠️ 注释。
  - 实测：COM31 用 Python 临时模拟三台从站（1 号回 5 个线圈、2 号回湿度 340/温度 259、10 号回 4 个浮点），COM30 上程序轮询，从站侧日志每轮打出 `addr=1 → addr=2 → addr=10` 全部应答成功，连跑多轮无报错；测完从站脚本和程序都已关闭。
  - ⚠️ 交付后修复（提交 `404dc8d`）：Designer 初版漏了 `this.Controls.Add(this.gb_Slave1/2/3)` 三行，窗体上什么都不显示（设计器和运行都是空白）；补上后已验证界面正常。
- ✅ 5.8 C#实现多从站数据写入（`xbd.MultiSlavePro`）：给 5 盏灯挂**公共 Click 事件 `Common_Label_Click`**（Designer 里每个灯一行 `Click += new EventHandler(...)`）——`sender is Label label` 拿到被点的灯，Tag（"0"~"4"）转 `Convert.ToUInt16` 当线圈号，按当前颜色定写 0/1（`BackColor == Color.Lime ? false : true`），调 `modbus.WriteSingleCoil(线圈号, 值, 1)` 发写线圈报文（功能码 05）。写完不直接改颜色，等下一轮轮询读回来灯才变。
  - 与视频一处不同：串口名 COM30（同 5.7）。老师中途把 `Convert.ToInt32` 改成 `ToUInt16` 配 `ushort` 参数，代码跟最终版。
  - 实测：COM31 模拟从站 + 自动化鼠标点灯，从站日志收到 `WRITE addr=1 coil=N -> ON/OFF, echoed`（FC05 原样回显），下一轮 FC01 读回 `[F,F,F,T,T]` 对应灯 3、4 变绿，与截图核对一致；测完清理。
- ✅ 5.9 ModbusSlave仿真多从站：**纯软件演示课，代码无改动**。老师用 Modbus Slave 开三个窗口仿真 1/2/10 号从站（COM19↔COM20；本机用 COM30↔COM31 的 Python 脚本等价），演示了浮点要选对 Display 里的字节顺序、以及 Setup → Communication... 报文日志排障。详见笔记《5.9 ModbusSlave仿真多从站》。**第 5 章至此完结。**
- ✅ 6.1 ModbusTCP通信格式说明：**纯理论课，代码无改动**。TCP 帧 = MBAP 报文头 7 字节（事务处理标识符/协议标识符/长度/单元标识符）+ 功能码 + 数据，去掉了 CRC；单元标识符在直连 TCP 设备时被忽略、走串口服务器时填从站站地址。详见笔记《6.1 ModbusTCP通信格式说明》。
- ✅ 6.2 功能码01读取输出线圈：**报文分析 + 软件演示课，代码无改动**。TCP 版功能码 01 = MBAP 报文头 7 字节 + RTU 版原样；实测请求 12 字节 `00 00 00 00 00 06 01 01 00 00 00 0A`、应答 11 字节 `00 00 00 00 00 05 01 01 02 55 01`（55=线圈 0/2/4/6/8 通）。详见笔记《6.2 功能码01读取输出线圈》。
- ✅ 6.3 功能码02读取输入线圈：**报文分析 + 软件演示课，代码无改动**。功能码 02 = 功能码 01 换编号，输入线圈只读；实测读 10 号起 20 个线圈：请求 `00 00 00 00 00 06 01 02 00 0A 00 14`、应答 `00 00 00 00 00 06 01 02 03 90 40 02`（90 40 02 = 线圈 14/17/24/27 通）。详见笔记《6.3 功能码02读取输入线圈》。
- ✅ 6.4 功能码03读取保持型寄存器：**报文分析 + 软件演示课，代码无改动**。TCP 版功能码 03 = MBAP 报文头 7 字节 + RTU 版原样，应答字节数 = 寄存器个数 × 2（不再 ÷8）；实测读 1 号起 2 个寄存器：请求 12 字节 `00 00 00 00 00 06 01 03 00 01 00 02`、应答 13 字节 `00 00 00 00 00 07 01 03 04 00 7B 01 C8`（00 7B=123、01 C8=456，高位字节在前）。详见笔记《6.4 功能码03读取保持型寄存器》。
- ✅ 7.1 TCPBase建立连接与断开（**第 7 章开课**，回到写代码）：`xbd.ModbusLib` 新增根目录 `TCPBase.cs`（视频就放在工程根，没进 Base 文件夹）——私有字段 `tcpClient`（TcpClient，.NET 对 Socket 的 TCP 专用封装）；4 个属性 SendTimeOut / ReceiveTimeOut = 500ms、ConnectTimeOut / MaxWaitTime = 2000ms；`Connect(ip, port)` 四步：①new TcpClient → ②`ConnectAsync(IPAddress.Parse(ip), port).Wait(ConnectTimeOut)` → ③异常返回 `CreateFailResult(ex.Message)` → ④`Connected` 为真把发送/接收超时写进 tcpClient 并返回成功，为假返回"连接超时"；`DisConnect()` 先判 `!=null` 再 `Close()`。详见笔记《7.1 TCPBase建立连接与断开》。
  - ⚠️ 超时提示文案：老师敲这行时被智能提示弹窗挡住、敲完立刻折叠了方法，视频全程没露出；按老师口述（"规定时间内没有连接上"）定为 `"连接超时"`，代码处有 ⚠️ 注释，文案不影响逻辑。
  - ⚠️ `using System.Net;`：帧里没拍到 using 区最终态，但 `IPAddress` 必须要这个命名空间，已加上。
  - 实测（PowerShell 加载 DLL 真调 `Connect`）：连 127.0.0.1:1503（无服务）→ 2005ms 失败"连接超时"；连 10.255.255.1:1503（静默丢包）→ 2000ms 失败"连接超时"；连本机临时 TcpListener → 0ms 成功、服务器侧确认收到连接；未连接先 `DisConnect()` 不抛异常（null 保护生效）。注意本机 loopback 拒绝也没走 ③ 异常分支，而是 Wait 挂满 2 秒放行走 ④ 超时分支——③ 只在 IP 格式非法这类"立刻能判定"的错误时触发。MSBuild 全解决方案 0 错误 0 警告。
- ✅ 7.2 SendAndReceive通用方法（`TCPBase.cs` 新增 `SendAndReceive(byte[] request)` 返回 `OperateResult<byte[]>`，骨架抄自 SerialBase 的 RTU 版再四处适配：`BytesToRead`→`Available`、`serialPort.Read`→`GetStream().Read`、总时长判定用 `MaxWaitTime`、循环里没有 Sleep 直接 continue）：加锁 `simpleHybirdLock.Enter()` → try{ 发请求 → 记时刻 → while 循环{有 `Available` 全捞进 MemoryStream；没数据时三选一：超 2000ms 返回"请求超时" / 读到过数据再读不到 break（收完了）/ 否则 continue} → `ToArray` 返回成功}；catch 返回 `ex.Message`；finally `Leave()` 解锁。新增字段 `simpleHybirdLock`（SimpleHybirdLock，Helper 文件夹里现成的）。详见笔记《7.2 SendAndReceive通用方法》。
  - ⚠️ `using System.IO;`：MemoryStream 必须要它，VS 自动补全帧里拍不到，已加（同 7.1 的 System.Net 情形）。
  - ⚠️ 视频里老师先把结尾写成 `CreateSuccessResult(request)`（把自己发的请求当结果返回，与 3.2 同款笔误），随即口述"要返回 response"并改正——最终版正确，工程跟最终版。
  - ⚠️ finally 块写完没滚进镜头：按老师口述（"try 后面加 finally，不管正常还是异常最后都要解锁"）写成 `simpleHybirdLock.Leave();`。
  - 实测（Python 起回显服务器 1503 / 只收不回 1504，PowerShell 加载 DLL 真调）：未连接先调 → 失败"未将对象引用设置到对象的实例。"（catch 生效）；连 1503 发 12 字节 FC03 请求 → 2ms 原样收回 12 字节；连 1504 只收不回 → 2000ms 返回"请求超时"（MaxWaitTime 生效）；同一条连接连发 3 次 → 全部成功（finally 解锁生效，无死锁）。MSBuild 0 错误 0 警告。
- ✅ 7.3 读取输出输入线圈方法编写（`Library` 文件夹新增 `ModbusTCP.cs`——TCP 版实现类，继承 TCPBase + 实现 IModbusRW，写法换**封装式**：拼接/验证/解析抽成 3 个共用私有方法）：`FunctionCode` 枚举（8 个功能码起名）；`SlaveId` 属性（默认 0x01）；`TransactionId` 只读属性（每次取值自增、65535 回 1，`lockobj` 锁自增）；`BuildReadMessageFrame`（读方法共用拼帧器，12 字节：事务2+协议0+长度6+从站+功能码+起始+数量）；`CheckResponse`（读应答长 `9+N`、写应答固定 12，再验下标 6 的单元标识符）；`AnalysisResponseMessage`（跳 9 字节取数据，线圈按位转字节化、寄存器整字节交）；`ReadCoils`/`ReadInputs` 各两重载（不带 slaveId 的用 SlaveId 属性）五步串联；6 个寄存器/写方法仍是桩（7.4~7.9 填）。详见笔记《7.3 读取输出输入线圈方法编写》。
  - ⚠️ 参数名 `reponse`（少个 r）是老师最终版原样拼写，工程照抄并留 ⚠️ 注释——跟视频对照代码时以它为准。
  - ⚠️ `transactionId` 初始值：视频先写 1、后改 0（口述"第一次取到 1"只有初始 0 才成立），工程跟最终版 = 0。
  - 实测（PowerShell 反射调 3 个私有方法，对照第 6 章抓包）：`BuildReadMessageFrame(0,10,1,ReadCoils)` → `00-01-00-00-00-06-01-01-00-00-00-0A` 与 6.2 实测请求一字节不差，第二次调用事务变 `00-02`（自增生效）；6.2 真实应答 → CheckResponse 通过；从站地址传错 / 砍 1 字节 → 分别报"单元标识符/长度验证不通过"并附报文 hex；解析 `55 01` → 16 字节 `01-00-01-00…`（低位在前，线圈 0/2/4/6/8 通）。MSBuild 0 错误 0 警告。
- ✅ 7.4 读取输出输入寄存器方法编写（填掉 03/04 两个桩——4 个读方法集齐）：`ReadHoldingRegisters`/`ReadInputRegisters` 各配两参数重载（转发 SlaveId）+ 三参数真方法，= ReadCoils 换四处：功能码换枚举值、数据段字节数从 ÷8 取整换成 `(ushort)(length * 2)`、返回类型 `<byte[]>`、解析结果不转 bool 不截取；新增 `#region 读取保持型寄存器`/`#region 读取输入寄存器`，与线圈两个 region 对称；3 个共用私有方法一行未动（封装式兑现）。详见笔记《7.4 读取输出输入寄存器方法编写》。
  - ⚠️ 老师最终版寄存器方法第五步传 `isBit = true`（按位拆）——寄存器本应传 false（原始字节直接交出）；7.4 口述"现在的代码可能还有一些问题，测试的时候才能看出来"，工程跟最终版 + ⚠️ 注释，8.x 测试课验证。实测已复现：`true` 把数据段 `00 7B 01 C8`（123/456）拆成 32 个按位 0x01/0x00 字节，`false` 才返回原始 4 字节。
  - 实测（PowerShell 反射，考题 = 6.4 抓包）：拼帧 `00-01-00-00-00-06-01-03-00-01-00-02` 与 6.4 实测请求一字节不差，第二次调用事务变 `00-02`（自增生效）；6.4 真实应答 `00 00 00 00 00 07 01 03 04 00 7B 01 C8` 过验证（13 = 9 + 2×2）；错从站 / 砍 1 字节 → 各自失败并附报文 hex。MSBuild 0 错误 0 警告。
- ✅ 7.5 写入单输出线圈方法编写（填掉 05 桩——写方法的第一个，并新增共用拼接器）：新私有方法 `BuildWriteMessageFrame(start, value, slaveId, functionCode, coilLength = 0)`——05/06 分支（长度固定 6，7 段 12 字节）+ 0F/10 分支（长度 `7 + value.Length`，数量 `coilLength == 0 ? value.Length / 2 : coilLength`，字节计数 `(byte)value.Length`，9 段）两个分支 7.5 就全部备好；`WriteSingleCoil` 五步串联三处与读不同：FF 00/00 00 暗号内联三元、`CheckResponse(..., false)`（写应答固定 12，7.2 公式的另一半）、第五步不走解析器改用 `ByteArrayLib.GetByteArrayEquals` 逐字节比较收发报文（一致才成功，否则失败"发送与返回报文不一致"）；返回类型保持接口的非泛型 `OperateResult`。详见笔记《7.5 写入单输出线圈方法编写》。
  - 实测（考题 = 第 6 章思维导图帧真实报文 + 回显服务器端到端）：05 拼帧 `00-01-00-00-00-06-01-05-00-05-FF-00`、0F 拼帧、10 拼帧分别与 6.6/6.8/6.9 实测请求一字节不差（事务标识符起点差一属正常）；回显应答过验证；`GetByteArrayEquals` 改 1 字节即 False；**端到端 `WriteSingleCoil(5, true)` 连回显服务器 → IsSuccess = True**（拼帧→发→回显→验证→比较全链路首次全绿）。MSBuild 0 错误 0 警告。
- ✅ 7.6 写入单输出寄存器方法编写（填掉 06 桩）：和 05 走同一拼接分支、同一套五步，仅两处不同——value 直传不展开暗号（寄存器值天生 2 字节）+ 开头新增参数校验（`value == null || value.Length != 2` → 失败"写入字节的长度必须是2"，入参保险第一次出现）。详见笔记《7.6 写入单输出寄存器方法编写》。
  - 实测（考题 = 6.7 抓包 + 回显服务器）：拼帧 `00-01-00-00-00-06-01-06-00-05-00-64` 与 6.7 实测请求一字节不差；校验拦下 null / 1 字节 / 3 字节三种错参；**端到端 `WriteSingleRegister(5, 00 64)` → IsSuccess = True**。MSBuild 0 错误 0 警告。
- ✅ 7.7 写入多输出线圈方法编写（填掉 0F 桩）：第一步 `ByteArrayLib.GetByteArrayFromBoolArray(values)` 打包 bool 数组（每 8 个线圈 1 字节，2.8 的打包规矩已封装进库）+ coilLength 手填 `(ushort)values.Length`；**0F 应答不是完整回显**（只有请求前 12 字节、长度字段固定 0006）——第五步造"应答预演"：`reqdata = sendCommand.Take(12)` 后改 `reqdata[4]=0x00; reqdata[5]=0x06;` 再 `GetByteArrayEquals(result.Content, reqdata)` 比较，失败文案 `"返回报文不正确，" + 报文 hex`（0F 特有，05/06 不带）；**0F 另配两参数重载**（转发 SlaveId，05/06 没有）；三个写方法各套 region（写入单输出线圈/写入单输出寄存器/写入多个输出线圈）。详见笔记《7.7 写入多输出线圈方法编写》。
  - 实测（考题 = 6.8 抓包，应答事务号跟请求走）：打包 `1111 → 0F`、16 位 `1101 两遍 → DD-DD`；拼帧 `00-01-00-00-00-08-01-0F-00-05-00-04-01-0F` 与 6.8 实测请求一字节不差；应答预演改长度后与应答逐字节相同（True），改 1 字节即 False；`CheckResponse` 收 6.8 应答通过。MSBuild 0 错误 0 警告。
- ✅ 7.8 写入多输出寄存器方法编写（填掉 10 桩）：从 0F 复制后改三处——value **直传不打包**、FC 改 WriteMultipleRegisters、**coilLength 不传**（默认 0 → 数量自动 = 字节数 ÷ 2）；新增两道入参保险：`values == null || values.Length == 0` → "写入字节数组不能为空"、`values.Length % 2 != 0` → "写入字节数组必须为偶数"（寄存器值 2 字节一个必须成对）；第五步与 0F 同款"应答预演"；10 也配两参数重载（转发 SlaveId）。至此 8 大功能码 16 个公开方法全部就位，剩写位 1 个桩留给 7.9。详见笔记《7.8 写入多输出寄存器方法编写》。
  - 实测（考题 = 6.9 抓包，应答事务号跟请求走）：拼帧 `00-01-00-00-00-0D-01-10-00-00-00-03-06-00-64-00-C8-01-2C`（19 字节）与 6.9 实测请求一字节不差；null/空/奇数字节三种错参各回对应文案；应答预演改长度后与 6.9 应答逐字节相同（True），改 1 字节即 False；`CheckResponse` 收 6.9 应答通过。MSBuild 0 错误 0 警告。
- ✅ 7.9 写入寄存器某个位方法编写（新增 `WriteRegisterBit`，非接口功能码）：从 ModbusRTU 原样复制（同接口、方法名参数一致、内部调用的读写在两边都存在，一行不用改）——读 03（`ReadHoldingRegisters(start,1)`）→ 改位（`ByteLib.SetbitValue`）→ 写 06（`WriteSingleRegister`）；address 格式 `"寄存器.位"`，三道入参文案（格式/数字/0-15 范围）；isLittleEndian 参数名与实际效果相反（RTU 时代已注明，默认 true = Modbus 标准位序）。**⚠️ 连锁坑（与 7.4 同源）**：TCP 版 03 读按老师最终版 isBit=true 交回 16 个位字节，`WriteSingleRegister` 校验必然拦"写入字节的长度必须是2"——8.x 测试课验证修正。第 7 章 9 个方法全部就位。详见笔记《7.9 写入寄存器某个位方法编写》。
  - 实测（确定性部分无网络依赖）：三道文案一字不差；例题位运算 `SetbitValue(34,3,true)=3C`、`SetbitValue(3C,3,false)=34`；连锁坑两头复现（isBit=true→16 字节 / 16 字节被 06 校验拦下）；无连接时读失败原样上抛不写。MSBuild 0 错误 0 警告。
- ✅ 8.1 ModbusTCP软件UI界面设计（第 8 章开课，测试软件逐个方法验证第 7 章通信库）：整窗体复制 FrmModbusRTU → FrmModbusTCP（三件套 .cs/.Designer.cs/.resx + 类名改）——读写测试区原样保留，通信参数区串口五参数换成 txt_IP(127.0.0.1)/txt_COMPort(502, BorderStyle=FixedSingle)，大小端保留，按钮文字"建立连接/断开连接"+控件名 btn_Connect/btn_DisConnect（旧事件绑定删、空方法重绑，逻辑 8.2 填）；InitParam 删串口块；modbus 字段换 ModbusTCP；Program.cs 启动 FrmModbusTCP；StoreArea 枚举提到命名空间级两窗体共用；图标素材缺跳过。详见笔记《8.1 ModbusTCP软件UI界面设计》。
  - 实测：MSBuild 0 错误；exe 启动窗体构造正常、进程稳定运行后结束。
- ✅ 8.2 通信参数初始化及连接断开：btn_Connect_Click（isConnected 防重复连 → `modbus.Connect(txt_IP.Text.Trim(), Convert.ToInt32(txt_Port.Text.Trim()))` → 成功置 isConnected=true 记"ModbusTCP连接成功"，失败上"ModbusTCP连接失败：+result.Message"）；btn_DisConnect_Click（`modbus.DisConnect()` + isConnected=false + "ModbusTCP断开连接成功"）；三条日志文案（已经建立连接/连接成功+失败带原因/断开连接成功）。端口号框是文字要 Convert.ToInt32；isConnected 是后续读写按钮的总开关（CommonVerify 第一条）。502 连不上先查端口占用（组态软件占 502 的坑，视频里改 503 测试；工程默认保留 502）。详见笔记《8.2 通信参数初始化及连接断开》。
  - 实测（回显服务器 1503，反射直调按钮方法）：连接 True+连接成功；重复连接→"已经建立连接"；断开 False+断开连接成功；连 1599 无人听→"连接失败：连接超时"且不上位。MSBuild 0 错误。8.1 遗留修正：端口框控件名 txt_COMPort → **txt_Port**（8.2 帧原分辨率实锤老师命名），标签"波特率"→"端口号"，窗体标题→"基于ModbusTCP开发通信测试平台"。
- ✅ 8.3 读取输入输出线圈方法测试（纯测试课，代码零改动——接口统一，界面层只换对象名）：Modbus Slave 开 503，输出线圈 0 起 5 个读出后改从站为 1 0 1 0 1 间隔再读，日志即时变 True False True False True；输入线圈 1x 同法验证。详见笔记《8.3 读取输入输出线圈方法测试》。
  - 实测（自写迷你 Modbus TCP 从站答 01/02，反射直调 btn_ReadData_Click）：输出线圈读 10 个与从站 0x55 0x01 逐位一致；输入线圈读 10 个与 0x0F 0x03 逐位一致（含跨字节边界）；寄存器区用读线圈正确报"暂时不支持该存储区"。顺带跟最终版：连接成功日志文案 →"ModbusTCP建立连接成功"（8.3 实拍）。MSBuild 0 错误。
- ✅ 8.4 读取输入输出寄存器方法测试（**修了一个真 bug**）：测试发现寄存器值全是怪数 → 断点看到应答被按位拆成 16 个字节 → 老师当场把 03/04 读第五步 `AnalysisResponseMessage` 的 isBit `true`→**`false`**（交原始字节）→ 值立刻正确（日志"读取成功：0 1 2 3 4 5 0 0 0 0"与 Slave 一致）。**7.4 的 ⚠️ 台账销账**，7.9 WriteRegisterBit 连锁解除、读改写全链实测通过。线圈（01/02）的 true 保持不动——isBit 含义闭环：true=线圈按位、false=寄存器原始字节。详见笔记《8.4 读取输入输出寄存器方法测试》。
  - 实测（自写迷你从站 v2：FC03/04 按字典答值、FC06 回显存储）：ReadHoldingRegisters(0,2) Content=00-0A-01-F4 原始字节；ReadInputRegisters 同；WriteRegisterBit("0.2",true) 全链 Success；回读=00-0E（14=10 位2 置1）；UI 读 保持型寄存器4x+Short → "读取成功：14 500"。MSBuild 0 错误。
- ✅ 8.5 写入单多输出线圈方法测试（纯测试课，代码零改动）：WriteBool 的"单写 05 / 多写 0F"分支直接可用——起始 4 写 1 走 05，起始 0 写 "1 0 1 1" 走 0F，Slave 表格跟着变；输入线圈1x 写入正确拦截。详见笔记《8.5 写入单多输出线圈方法测试》。
  - 实测（自写从站 v3：FC05 回显、FC0F 按位存储、FC01 字典回读，反射直调按钮）：单写 05 成功且从站线圈 4=通；多写 0F 成功且从站 0~3=通断通通；读回 True False True True True 与写入+既有状态逐位一致；输入线圈1x 写入报"该存储区暂时不支持写入"。MSBuild 0 错误。
- ✅ 8.6 写入单多个寄存器方法测试（纯测试课，代码零改动）：WriteShort 的"单写 06 / 多写 10"分支直接可用——保持型寄存器4x + Short 写 `100`（06）和 `200 1000 300`（10），Slave 表格与 Traffic 报文跟着变；寄存器写入时"读取数量"框不参与（写几个数由写入值个数决定）。详见笔记《8.6 写入单多个寄存器方法测试》。
  - 实测（自写从站 v3：FC06/FC10 写入字典、FC03 按字典回读，反射直调按钮）：单写 06 成功且从站 reg2=00-64；多写 10 成功且从站 reg2..4=00-C8-03-E8-01-2C（与老师 Traffic 帧 200/1000/300 一致）；UI 读回 "读取成功：200 1000 300"。MSBuild 0 错误。
- ✅ 8.7 写入寄存器位地址方法测试（第 8 章收官，代码零改动）：UI 走 WriteBool 的保持型寄存器4x 分支——存储区 保持型寄存器4x + Bool + 数量框当位序号 → WriteRegisterBit("0.2", true) 全链 写入成功；多位写入和非法存储区正确拦截。**第 8 章测试全部通过，9 个方法读/写/写位三条链路都有真从站背书**。详见笔记《8.7 写入寄存器位地址方法测试》。
  - 实测（自写从站 v3，反射直调按钮）：写位 起始0/位序号2/写1 → 写入成功且回读 reg0=00-0E（10 置位 2 = 14）；多位写 "1 0" → "寄存器位写入只支持单个写入"；输入线圈1x → "该存储区暂时不支持写入"。MSBuild 0 错误。

## 与视频的五处不同（故意改的，代码逻辑没变）

1. **DataConvertLib 目标框架 v4.6 → v4.8**：你这台电脑没装 .NET 4.6 目标包（装了 4.8），编译不过；库里没有任何 4.6 专属代码，统一成 v4.8 最省事。
2. **SerialBase.cs 笔误一（3.1）**：视频 `this.serialPort.ReadTimeout = WriteTimeOut;` 左边属性名写错（应为 `WriteTimeout`，.NET 写超时一直没被赋值；两值同为 500 所以老师没发现）。已改正并留 ⚠️ 注释。
3. **SerialBase.cs 笔误二（3.2）**：视频 SendAndReceive 结尾 `return OperateResult.CreateSuccessResult(request);` 把自己发出去的请求当结果返回了，应为 **`response`**（收到的应答）。已改正并留 ⚠️ 注释——照抄视频的话，不管从站回什么，你拿到的永远是自己发的那串。
4. **ModbusRTU.cs 笔误三（3.6）**：视频 `WriteSingleCoil` 最外层 else 写 `return OperateResult.CreateFailResult(result);`，编译不过（CS1503：不带尖括号的 `CreateFailResult` 没有"收一个结果"的版本）。改为 `return new OperateResult(false, result.ErrorCode, result.Message);`，已留 ⚠️ 注释。
5. **FrmModbusRTU.cs：5 个写寄存器方法加了 `try/catch`（4.7 的 `WriteShort`，4.8 的 `WriteUShort/WriteInt/WriteUInt/WriteFloat` 同样加）**：视频里写入值填不合法的数（如 `50000`、`abc`）时类库会抛异常，程序没有接住。加了 `try/catch` 后，这种情况不发送报文，日志写“写入失败：”加类库报错的话。写入正常的数时和视频一样。

## 学习建议

- 第 7 章进行中：主看对象 `Library\ModbusTCP.cs`（对照《7.3》《7.4》笔记读：3 个共用私有方法 + 4 个读方法五步串联；05~10 六个写方法还是桩）+ 根目录 `TCPBase.cs`（对照《7.1》《7.2》：连接/断开 + 收发管道）。
- `Library\ModbusRTU.cs` 对照 3.x 笔记：9 个方法都填完了。建议按"第五步怎么写"分三组读——读方法（3.4/3.5，挖数据）、写单个（3.6/3.7，整条比）、写多个（3.8/3.9，比前 6 字节），最后看 `WriteRegisterBit`（3.10，怎么把读和写拼起来）。
- `Interface\IModbusRW.cs` 对照《3.3》：8 行签名逐行问自己"对应哪个功能码"。
- `Base\SerialBase.cs` 对照《3.1》《3.2》；合上笔记能复述 Open 五步 + SendAndReceive 六步才算过。
- 自测三问先自己答，再展开答案。
- 3.5 更正：本工程 CRC 表曾有 12 项与资料 `CRC.txt` 不符（3.4 手抄错误），已改正并用第 2 章例报文实测通过；报错提示字符串改为视频原样的半角冒号 `"返回报文错误: "`。
- 3.6 实测：用工程 DLL 对 2.6 例应答（照抄 / 内容不同 / 改坏 1 字节 / 5 字节异常应答）走了一遍三条检查，停的位置和提示都符合预期；2 条请求 CRC 与独立算法一致。
- 3.7 实测：**真实调用** `WriteSingleRegister` 传 `null` 和 3 字节数组，都在入参检查处返回失败、没碰串口；2.7 例应答（照抄 / 地址不同 / 值不同 / 改坏 1 字节 / 5 字节异常应答）按方法里的三句判断顺序走，停的位置和提示都符合预期。
- 3.8 实测：**真实调用**打包函数（4 组 `bool[]`，打包后拆回与原数组一致；空数组抛 `ArgumentNullException`）；2.8 例应答（照抄前 6 字节 / 起始地址不同 / 数量不同 / 功能码不同 / 改坏 1 字节 / 原样回发请求 / 异常应答）停的位置和提示都符合预期。
- 3.9 实测：**真实调用** `WriteMultipleRegisters` 传 `null`、空数组、3 字节、1 字节，都在入参检查处返回失败、没碰串口；2.9 例应答 7 种情况都符合预期。
- 3.10 实测：**真实调用** `WriteRegisterBit` 传 10 种错误地址，三条提示都正确；`SetbitValue` 7 组实测只改指定位。读、改、写三段要连串口，没执行过。
- 3.8~3.10 视频代码与工程没有需要修正的差异。
- 视频和代码冲突时（比如上面那处笔误），以修正后的代码为准，并回笔记核对原因。
