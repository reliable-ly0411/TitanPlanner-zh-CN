# 电池监测同名记录中英对照

下表按原文区分 7 个后缀的 15 种说明。首个实例使用 `BATT_`，其余依次为 `BATT2_` 至 `BATT9_`、`BATTA_` 至 `BATTG_`。表中以首个实例为例，其他实例仅将正文中的 `BATT_VOLT_PIN` 换成相应实例的原键。相同正文合并列出，各实例的字段以相应版本的官方参数表为准。

正式资料涉及 3,040 个版本键，模拟器资料涉及 1,008 个构建键。单凭键名无法确定当前后端。表内设备名和示例值照原文列出，不作为当前设备的设置建议。十进制地址说明仅见于本批部分模拟器文档。

| 键后缀 | 原文差异 | 英文原文 | 中文对照 |
|---|---|---|---|
| `AMP_OFFSET` | 模拟与合成电流 | Voltage offset at zero current on current sensor for Analog Sensors. For Synthetic Current sensor, this offset is the zero throttle system current and is added to the calculated throttle base current. | 模拟传感器使用电流传感器在零电流时的电压偏移。合成电流传感器使用零油门时的系统电流偏移，并将其加到根据油门计算的基础电流上。 |
| `AMP_OFFSET` | 仅说明零电流 | Voltage offset at zero current on current sensor | 电流传感器在零电流时的电压偏移。 |
| `AMP_PERVLT` | 含设备示例及合成电流 | Number of amps that a 1V reading on the current sensor corresponds to. With a Pixhawk using the 3DR Power brick this should be set to 17. For the Pixhawk with the 3DR 4in1 ESC this should be 17. For Synthetic Current sensor monitors, this is the maximum, full throttle current draw. | 电流传感器读数为 1 V 时对应的电流安培数。原文给出的 Pixhawk 搭配 3DR Power brick 和搭配 3DR 4in1 ESC 的数值均为 17。对于合成电流监测器，该值表示全油门时的最大耗电电流。 |
| `AMP_PERVLT` | 仅说明换算关系 | Number of amps that a 1V reading on the current sensor corresponds to. | 电流传感器读数为 1 V 时对应的电流安培数。 |
| `CURR_PIN` | 未指明芯片 | Sets the analog input pin that should be used for current monitoring. | 指定用于监测电流的模拟输入引脚。 |
| `CURR_PIN` | AD7091R5 | Sets the analog input pin that should be used for Current monitoring on AD7091R5. | 指定 AD7091R5 上用于监测电流的模拟输入引脚。 |
| `I2C_ADDR` | 仅地址 | Battery monitor I2C address | 电池监测器的 I2C 地址。 |
| `I2C_ADDR` | 说明零值探测 | Battery monitor I2C address. If this is zero then probe list of supported addresses | 电池监测器的 I2C 地址。若为零，则探测所支持的地址列表。 |
| `I2C_ADDR` | 注明十进制及零值探测 | Battery monitor I2C address in decimal. If this is zero then probe list of supported addresses | 电池监测器的十进制 I2C 地址。若为零，则探测所支持的地址列表。 |
| `MAX_AMPS` | INS2XX（照录） | This controls the maximum current the INS2XX sensor will work with. | 决定 INS2XX 传感器可工作的最大电流。 |
| `MAX_AMPS` | INA239 | This controls the maximum current the INA239 sensor will work with. | 决定 INA239 传感器可工作的最大电流。 |
| `VOLT_MULT` | 含设备示例 | Used to convert the voltage of the voltage sensing pin (BATT_VOLT_PIN) to the actual battery's voltage (pin_voltage * VOLT_MULT). For the 3DR Power brick with a Pixhawk, this should be set to 10.1. For the Pixhawk with the 3DR 4in1 ESC this should be 12.02. For the PX using the PX4IO power supply this should be set to 1. | 将电压采样引脚（BATT_VOLT_PIN）的电压换算为实际电池电压（pin_voltage * VOLT_MULT）。原文列出的倍率为 Pixhawk 搭配 3DR Power brick 时 10.1，Pixhawk 搭配 3DR 4in1 ESC 时 12.02，PX 使用 PX4IO 电源时 1。 |
| `VOLT_MULT` | 仅说明换算关系 | Used to convert the voltage of the voltage sensing pin (BATT_VOLT_PIN) to the actual battery's voltage (pin_voltage * VOLT_MULT). | 将电压采样引脚（BATT_VOLT_PIN）的电压换算为实际电池电压（pin_voltage * VOLT_MULT）。 |
| `VOLT_PIN` | 未指明芯片 | Sets the analog input pin that should be used for voltage monitoring. | 指定用于监测电压的模拟输入引脚。 |
| `VOLT_PIN` | AD7091R5 | Sets the analog input pin that should be used for voltage monitoring on AD7091R5. | 指定 AD7091R5 上用于监测电压的模拟输入引脚。 |
