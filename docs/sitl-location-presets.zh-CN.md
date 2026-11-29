# SITL 中国地点预设

在增强简体中文的「模拟」页用「地点类别」查找场地，再从「位置」下拉框明确选择起点。切换类别时保留已选起点。展开下拉可读完整名称。Woodley 可手选，自定义地点与地图选点使用现有入口。

这些坐标仅用于 SITL 初始化。仿真海拔使用现有地形查询，单位为米 MSL。离线缺少有效地形时使用程序既有的 10 m 回退值。

## 内置地点

| 稳定 ID | 场地和类别 | WGS‑84 起点及真北航向 | 核对依据 |
| --- | --- | --- | --- |
| `builtin:cn-changsha-kaihui` | CADC 2023 全国总决赛，长沙开慧通用机场 | 28.59165° N，113.18732° E，157° | 用跑道两端点算中点及东南向方位角，取整至 1°。坐标保留五位小数，来源精度限于公开图层。跑道中点为仿真参考点。 [国家体育总局赛事报道](https://www.sport.gov.cn/n20001280/n20001265/n20067706/c26568502/content.html) · [OSM 跑道线](https://www.openstreetmap.org/way/1209493707) |
| `builtin:cn-deqing-moganshan` | CUADC 2025 全国总决赛，德清莫干山通用机场 | 30.50440° N，120.10740° E，258° | 采用公开跑道中心线的中点，沿轴线向西南偏西。按 WGS‑84 计算约 258.4°，取整至 1°。 [南昌航空大学赛事报道](https://www.nchu.edu.cn/xwzx/jcdt1/content_185378) · [民航浙江监管局 26 号跑道记录](https://www.caac.gov.cn/XXGK/XXGK/ZFDXAL/202610/P020261008626355068329.pdf#page=1) · [OSM 跑道线 v2](https://www.openstreetmap.org/way/958849989/history/2) |
| `builtin:cn-buaa-shahe-stadium` | 校园操场，北京航空航天大学沙河校区体育场 | 40.15106° N，116.26993° E，355° | 取田径场内足球场中心。以足球场两短边中点连线求得操场长轴的北向真方位，取整至 1°，仅作离线仿真朝向。 [北航沙河校区校园图与场地表（第 2–4 页，27 号）](https://global.buaa.edu.cn/__local/3/AC/4B/92F9D99881224EB99D3029CC236_9947A252_2EFC54.pdf#page=2) · [北航运动会报道](https://news.buaa.edu.cn/info/1002/57234.htm) · [OSM 内场多边形 v1](https://www.openstreetmap.org/way/992687691/history/1) |
| `builtin:cn-nuaa-tianmuhu-west-track` | 校园操场，南京航空航天大学天目湖校区西田径场 | 31.37453° N，119.47493° E，000° | 取内足球场中心，以南北短边中点求取操场长轴。坐标保留五位小数，长轴约 000°，图层精度不足以声明小数角度。 [南航体育部场馆目录](https://sport.nuaa.edu.cn/14226/list.htm) · [校方场馆说明](https://sport.nuaa.edu.cn/_upload/article/files/ec/8b/7dbda94544cd81ccbd4629aeb7e7/51437a9c-d4d2-4b34-bc3e-4b69c3f5c770.pdf) · [OSM 内场多边形](https://www.openstreetmap.org/way/1057828930) |

2026-11-29 核对。仿真起点为公开图层估计值，实际赛事各分项的起飞位置与方向待核。预设几何取自 © OpenStreetMap contributors 的公开要素，适用 [ODbL 1.0](https://www.openstreetmap.org/copyright)。用 [EOX Sentinel‑2 cloudless 2024](https://eox.at/2025/03/sentinel-2-cloudless-2024/) 的 EPSG:4326 图像目视复核场地与大致朝向。影像仅供核对，随包数据为仿真参考点。

[Issue #67](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/issues/67) 继续跟踪其他全国总决赛、分站赛和各校区场地。已知赛址与已核坐标分别登记，线上场次无需设置线下起点。
