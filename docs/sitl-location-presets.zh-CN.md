# SITL 中国地点预设

## 模拟页排布

最大化窗口后，地图下方为地点与高级选项，集群按钮、机型卡各占独立一行。空间不足时按实际文字及图标宽度均衡换行。QuadPlane 4+1 在最右侧。

Windows 10 上使用 `677793d7` 便携包，1600×900、125% 缩放，应用收到 96 DPI。模拟页客户区 1263×613，五个集群按钮同排，五张机型卡同排，标题均可见。验收只检查排布。

## 选择地点

在增强简体中文的「模拟」页用「地点类别」查找场地，再从「位置」下拉框明确选择起点。切换类别时保留已选起点。展开下拉可读完整名称。Woodley 可手选，自定义地点与地图选点使用现有入口。

这些坐标仅用于 SITL 初始化。仿真海拔使用现有地形查询，单位为米 MSL。离线缺少有效地形时使用程序既有的 10 m 回退值。

## 内置地点

| 稳定 ID | 场地和类别 | WGS‑84 起点及真北航向 | 核对依据 |
| --- | --- | --- | --- |
| `builtin:cn-changsha-kaihui` | CADC 2023 全国总决赛，长沙开慧通用机场 | 28.59165° N，113.18732° E，157° | 用跑道两端点算中点及东南向方位角，取整至 1°。坐标保留五位小数，来源精度限于公开图层。跑道中点为仿真参考点。 [国家体育总局赛事报道](https://www.sport.gov.cn/n20001280/n20001265/n20067706/c26568502/content.html) · [OSM 跑道线](https://www.openstreetmap.org/way/1209493707) |
| `builtin:cn-dingzhou-shuaicun` | CUADC 2023、2024 全国总决赛，定州帅村通用机场 | 38.55810° N，115.14039° E，051° | 两届共用同一场地。用可见跑道铺面的中点作仿真参考点，沿轴线向东北。 [2023 CUADC 主办方](https://cuadc.cn/NewsDetail.aspx?ID=20) · [2024 桂林航天工业学院参赛报道](https://guat.edu.cn/info/1379/20818.htm) · [2024 北航参赛报道](https://news.buaa.edu.cn/info/1002/63610.htm) |
| `builtin:cn-bazhong-wugujie-venue-a` | CADC 2024 全国总决赛，巴中五谷街 A 场 | 31.85788° N，106.89635° E，355° | 取赛事期间可辨混凝土铺面长轴的中点，沿轴线近北向。 [国家体育总局赛事报道](https://www.sport.gov.cn/n20001280/n20001265/n20067664/c28194118/content.html) · [巴中日报分场与实景](https://www.sohu.com/a/815176358_121106884) |
| `builtin:cn-deqing-moganshan` | CUADC 2025 全国总决赛，德清莫干山通用机场 | 30.50440° N，120.10740° E，258° | 采用公开跑道中心线的中点，沿轴线向西南偏西。按 WGS‑84 计算约 258.4°，取整至 1°。 [南昌航空大学赛事报道](https://www.nchu.edu.cn/xwzx/jcdt1/content_185378) · [民航浙江监管局 26 号跑道记录](https://www.caac.gov.cn/XXGK/XXGK/ZFDXAL/202610/P020261008626355068329.pdf#page=1) · [OSM 跑道线 v2](https://www.openstreetmap.org/way/958849989/history/2) |
| `builtin:cn-hefei-luogang-dream-lawn` | CADC 2026 全国总决赛，合肥骆岗公园梦想大草坪 | 31.77315° N，117.30799° E，315° | 取梦想大草坪南端草地的长轴中点，沿草坪向西北。 [体育总局通知](https://www.sport.gov.cn/hgzx/n15154/c29850998/content.html) · [合工大赛事报道](https://ast.hfut.edu.cn/2026/1020/c2824a323951/page.htm) · [OSM 草坪南端地块 v9](https://www.openstreetmap.org/way/1196676236/history/9) |
| `builtin:cn-zigong-fengming` | CUADC 2026 全国总决赛，自贡凤鸣通用机场 | 29.37590° N，104.62511° E，031° | 取凤鸣 03/21 标绘中心线中点，沿轴线向东北。 [南昌航空大学赛事报道](https://www.nchu.edu.cn/xwzx/jcdt1/content_197024) · [民航局资料](https://www.caac.gov.cn/XXGK/XXGK/JYTNDF/202201/t20220110_210837.html) · [OSM 凤鸣跑道线 v3](https://www.openstreetmap.org/way/805312964/history/3) |
| `builtin:cn-buaa-shahe-stadium` | 校园操场，北京航空航天大学沙河校区体育场 | 40.15106° N，116.26993° E，355° | 取田径场内足球场中心。以足球场两短边中点连线求得操场长轴的北向真方位，取整至 1°，仅作离线仿真朝向。 [北航沙河校区校园图与场地表（第 2–4 页，27 号）](https://global.buaa.edu.cn/__local/3/AC/4B/92F9D99881224EB99D3029CC236_9947A252_2EFC54.pdf#page=2) · [北航运动会报道](https://news.buaa.edu.cn/info/1002/57234.htm) · [OSM 内场多边形 v1](https://www.openstreetmap.org/way/992687691/history/1) |
| `builtin:cn-nuaa-tianmuhu-west-track` | 校园操场，南京航空航天大学天目湖校区西田径场 | 31.37453° N，119.47493° E，000° | 取内足球场中心，以南北短边中点求取操场长轴。坐标保留五位小数，长轴约 000°，图层精度不足以声明小数角度。 [南航体育部场馆目录](https://sport.nuaa.edu.cn/14226/list.htm) · [校方场馆说明](https://sport.nuaa.edu.cn/_upload/article/files/ec/8b/7dbda94544cd81ccbd4629aeb7e7/51437a9c-d4d2-4b34-bc3e-4b69c3f5c770.pdf) · [OSM 内场多边形](https://www.openstreetmap.org/way/1057828930) |

首批场地于 2026-11-29 核对。仿真起点为公开图层估计值，实际赛事各分项的起飞位置与方向待核。开慧、德清、骆岗、凤鸣和两个校园场地的预设几何取自 © OpenStreetMap contributors 的公开要素，适用 [ODbL 1.0](https://www.openstreetmap.org/copyright)。首批场地用 [EOX Sentinel‑2 cloudless 2024](https://eox.at/2025/03/sentinel-2-cloudless-2024/) 的 EPSG:4326 图像目视复核场地与大致朝向。影像仅供核对，随包数据为仿真参考点。

## 定州帅村参考点复算

北航的现场照片可读到机库上的「定州帅村机场」字样，另一视角可见跑道、连接铺面和机库的相对布局。这些特征与赛事期间的卫星图相符。照片用于确认场地，坐标和真方位取自 Copernicus Sentinel‑2 L2A。 [机库照片](https://news.buaa.edu.cn/__local/5/04/A1/3254694F68D01685BF1FEF43DD1_65CD71B2_6931B.png) · [跑道及机库俯拍](https://news.buaa.edu.cn/__local/0/2C/AC/A6A36D0EA4267F4A757F79955C8_CA874FA8_57A20.png) · [2024-09-23 场景与 visual 资产](https://earth-search.aws.element84.com/v1/collections/sentinel-2-l2a/items/S2B_50SLH_20240923_0_L2A)

在原始 10 m TCI GeoTIFF 上，以左上角为零基，取可见铺面西南、东北两端的像元中心（列、行分别为 `3774,3081` 和 `3819,3046`）。按图像的 EPSG:32650 仿射变换求出两点后转成 WGS‑84，沿两点间测地线取中点，西南至东北的真方位约 51°。五位小数用于复现程序中的仿真点，精度受 10 m 像元与定位误差限制。中点与真北航向均为仿真初始化值，2023 和 2024 年各分项的实际起飞点与方向待核。 [Sentinel‑2 L2A 产品规格](https://sentinels.copernicus.eu/sentinel-data-access/sentinel-products/sentinel-2-data-products/collection-1-level-2a)

## 巴中五谷街 A 场参考点复算

巴中日报把 A 场指向五谷街百花石材厂旁，给出长 200 余米、宽 60 米的场地尺寸。赛前的现场照片沿白色铺面向北，可见南端红色铺地、两侧草带、西侧多层建筑、东侧长厂房和右前方山脊。赛前 10 月 9 日、比赛期 10 月 14 日及赛后 10 月 22 日的 2024 年 Sentinel‑2 影像在同一地块都可辨白色长条、南端红色区、两侧草带及相邻建筑。8 月影像上为未硬化的地面。由铺面南端向北比对，Copernicus DEM 的显著山脊峰位在右前方，与现场照片一致。五谷街药厂地块和驾考场用于收窄搜索范围。 [巴中日报 A 场照片](https://q0.itc.cn/q_70/images03/20241010/97acf6f616284225b33644f7d40c7c26.jpeg) · [四川在线比赛现场](https://sichuan.scol.com.cn/ggxw/202410/82633459.html) · [2024-08-23 Sentinel‑2](https://earth-search.aws.element84.com/v1/collections/sentinel-2-l2a/items/S2B_48SXA_20240823_0_L2A) · [赛中 2024-10-14 Sentinel‑2](https://earth-search.aws.element84.com/v1/collections/sentinel-2-l2a/items/S2A_48SXA_20241014_0_L2A) · [Copernicus DEM](https://registry.opendata.aws/copernicus-dem/)

在 2024-10-09 和 2024-10-22 两期原始 visual GeoTIFF 上，取零基列 `7938–7944`、行 `7366–7383` 的 10 m 像元。每行用亮度给白色铺面加权，权重为 `max(min(R,G,B)−145,0)`，最大最小通道差达到 50 的像元权重为零。平均两期的逐行加权列重心，再用最小二乘拟合列重心随行号的变化。用拟合线在首末行的像元中心按 EPSG:32648 仿射变换转成 WGS‑84，取两点间测地线中点。两期独立复算的北向分别约 357.0°、357.5°，合算约 357.2°，按 5° 取整为 355°。取样覆盖白色铺面中段。各比赛分项实际起飞点和飞行方向仍待原始场地图。本项于 2026-11-30 核对。 [2024-10-09 Sentinel‑2](https://earth-search.aws.element84.com/v1/collections/sentinel-2-l2a/items/S2B_48SXA_20241009_0_L2A) · [2024-10-22 Sentinel‑2](https://earth-search.aws.element84.com/v1/collections/sentinel-2-l2a/items/S2B_48SXA_20241022_0_L2A)

## 2026 年两处参考点复算

- 骆岗公园。合工大赛事报道确认梦想大草坪用于室外组别。选南端草地作为仿真参考面，在 OSM 草坪边界上取西北端横截面的 `11103921331`、`11103921326` 两节点，以及东南端横截面的 `11103921332`、`13429911813` 两节点。分别求两对节点的 WGS‑84 测地线中点，再取中点连线的中心及东南至西北真方位约 315.3°。草坪与旁边原机场铺面分列。 [OSM 梦想大草坪关系 v2](https://www.openstreetmap.org/relation/20671183/history/2) · [2026-10-12 Sentinel‑2 场景](https://earth-search.aws.element84.com/v1/collections/sentinel-2-l2a/items/S2C_50SNA_20261012_0_L2A)
- 自贡凤鸣。民航局资料记载凤鸣 1200 m 跑道。采用 OSM 东侧凤鸣跑道线的西南、东北端节点 `5281298179`、`5281298180`，取 WGS‑84 测地线中点及东北向真方位约 31.4°。2026 年影像可辨认东侧较短的凤鸣铺面和西侧另一个机场较长的铺面。 [四川统一战线赛场报道](https://www.sctyzx.gov.cn/yb/202610/54322782.html) · [2026-10-07 Sentinel‑2 场景](https://earth-search.aws.element84.com/v1/collections/sentinel-2-l2a/items/S2C_48RVT_20261007_0_L2A)

两处于 2026-11-30 核对。参考点和真北航向用于仿真初始化。各分项实际使用的起飞位置及朝向待核。

## 分站和校园场地复算

本批新增场地于 2026-11-30 核对。分站采用同一场地内可复算的跑道参考面，实际分项起飞点待核。大浦取公开跑道两端的中点及北向方位。南京采用旧跑道中段的可辨铺面，取长轴中心及东北向方位。选用的是仍可在 2026 年场景识别的部分。 [南京市跑道公园建设说明](https://www.nanjing.gov.cn/zt/njcxtjcsgxdzyjrxzhcs/gztj/202607/t20260710_5874823.html) · [南航东部赛区现场照片](https://nuaa.edu.cn/2026/0818/c19834a408549/page.htm)

校园场地取足球场或可辨田径场内场的中心，使用操场长轴上朝北的一端计算真方位。表内 OSM 两个节点以斜杠成组，取每组测地线中点。箭头分隔两端，计算两端间的 WGS‑84 测地线中心和朝北方位角。地图坐标保留五位小数以便复算，OSM 测得航向取整至 1°。图形数据来自 © OpenStreetMap contributors，适用 [ODbL 1.0](https://www.openstreetmap.org/copyright)。

表内 EOX 窗口依次为西、南、东、北边界，使用 WMS 1.1.1、图层 `s2cloudless-2024`、`SRS=EPSG:4326` 和 850×850 像素。所列点为零基像元中心（列、行）。带场景链接的像元同样以列、行列出，在其原始 Sentinel‑2 L2A visual GeoTIFF 上按仿射变换转成 WGS‑84。影像量测航向取最接近的 5°，小数坐标用于复算，定位精度受 10 m 分辨率及影像时相限制。 [EOX 影像说明](https://eox.at/2025/03/sentinel-2-cloudless-2024/) · [EOX WMS](https://tiles.maps.eox.at/wms?service=WMS&request=GetCapabilities)

| 稳定 ID | 场地 | WGS‑84 起点及真北航向 | 场地与几何来源 |
| --- | --- | --- | --- |
| `builtin:cn-buaa-hangzhou-stadium` | 北京航空航天大学 · 杭州国际校园体育场 | 30.35945° N，119.97030° E，000° | [北航杭州国际校园体育场](https://h3i.buaa.edu.cn/info/1670/3527.htm) · EOX 窗口 `119.963,30.355,119.984,30.37`，`295,572`、`295,623` |
| `builtin:cn-buaa-xueyuanlu-stadium` | 北京航空航天大学 · 学院路校区体育场 | 39.97888° N，116.33979° E，356° | [北航后勤服务中心场地清单](https://bhhq.buaa.edu.cn/info/1019/2778.htm) · [OSM v2](https://www.openstreetmap.org/way/749675151/history/2)，`7010396541 / 7010396529 → 7010396550 / 7010396542` |
| `builtin:cn-cafuc-guanghan-east-track` | 中国民用航空飞行学院 · 广汉校区东区运动场 | 30.95580° N，104.30826° E，001° | [中飞院广汉体育场馆图](https://abxy.cafuc.edu.cn/__local/9/D3/57/25A87AFF0A63A18ED4EF40479C3_32F672FD_3B990C.pdf) · [OSM v2](https://www.openstreetmap.org/way/1482519962/history/2)，`13595352610 / 13595352611 → 13595352612 / 13595352609` |
| `builtin:cn-cafuc-guanghan-west-track` | 中国民用航空飞行学院 · 广汉校区西区运动场 | 30.95332° N，104.30244° E，000° | [中飞院广汉体育场馆图](https://abxy.cafuc.edu.cn/__local/9/D3/57/25A87AFF0A63A18ED4EF40479C3_32F672FD_3B990C.pdf) · [OSM v2](https://www.openstreetmap.org/way/1482519963/history/2)，`13595352614 / 13595352615 → 13595352616 / 13595352613` |
| `builtin:cn-cafuc-tianfu-east-track` | 中国民用航空飞行学院 · 天府校区东侧运动场 | 30.29370° N，104.37867° E，044° | [中飞院天府校区规划及场馆图](https://cam.cafuc.edu.cn/xygk/cdtfxq.htm) · [OSM v1](https://www.openstreetmap.org/way/1316114915/history/1)，`12181868379 / 12181868380 → 12181868381 / 12181868382` |
| `builtin:cn-cafuc-tianfu-south-track` | 中国民用航空飞行学院 · 天府校区南侧运动场 | 30.28722° N，104.37606° E，000° | [中飞院天府校区规划及场馆图](https://cam.cafuc.edu.cn/xygk/cdtfxq.htm) · [OSM v1](https://www.openstreetmap.org/way/1316114911/history/1)，`12181868255 / 12181868256 → 12181868257 / 12181868258` |
| `builtin:cn-cafuc-tianfu-west-track` | 中国民用航空飞行学院 · 天府校区西侧运动场 | 30.29229° N，104.36964° E，000° | [中飞院天府校区规划及场馆图](https://cam.cafuc.edu.cn/xygk/cdtfxq.htm) · [OSM v1](https://www.openstreetmap.org/way/1316114913/history/1)，`12181868317 / 12181868318 → 12181868319 / 12181868320` |
| `builtin:cn-cap-longquanyi-track` | 成都航空职业技术大学 · 龙泉驿校区运动场 | 30.53130° N，104.23471° E，357° | [成航两校区运动场活动](https://www.cap.edu.cn/info/1161/195251.htm) · [OSM v1](https://www.openstreetmap.org/way/181545164/history/1)，`1919585302 / 1919585871 → 1919584946 / 1919585203` |
| `builtin:cn-cap-xindu-track` | 成都航空职业技术大学 · 新都校区运动场 | 30.71948° N，104.24811° E，345° | [成航新都校区田径运动会](https://www.cap.edu.cn/hkzb/info/1271/11241.htm) · [Sentinel‑2](https://earth-search.aws.element84.com/v1/collections/sentinel-2-l2a/items/S2A_48RVU_20261121_1_L2A)，`2803,121`、`2806,131` |
| `builtin:cn-cauc-dongli-north-track` | 中国民航大学 · 东丽校区北区田径场 | 39.11171° N，117.34544° E，299° | [中国民航大学体育部体测场地](https://www.cauc.edu.cn/tyb/info/1125/1471.htm) · [OSM v1](https://www.openstreetmap.org/way/1328590012/history/1)，`12292040523 / 12292040545 → 12292040541 / 12292040528` |
| `builtin:cn-cauc-dongli-south-east-track` | 中国民航大学 · 东丽校区南区东田径场 | 39.10389° N，117.35087° E，359° | [中国民航大学体育部体测场地](https://www.cauc.edu.cn/tyb/info/1125/1471.htm) · [OSM v2](https://www.openstreetmap.org/way/1328590006/history/2)，`12292036678 / 12292036683 → 12292036660 / 12292036688` |
| `builtin:cn-cauc-dongli-south-west-track` | 中国民航大学 · 东丽校区南区西田径场 | 39.10385° N，117.34931° E，359° | [中国民航大学南区西田径场活动通知](https://www.cauc.edu.cn/zhv5/info/1029/16036.htm) · [OSM v2](https://www.openstreetmap.org/way/1328590009/history/2)，`12292040461 / 12292040437 → 12292040441 / 12292040462` |
| `builtin:cn-cauc-ninghe-track` | 中国民航大学 · 宁河校区田径场 | 39.25735° N，117.44931° E，357° | [中国民航大学体育部体测场地](https://www.cauc.edu.cn/tyb/info/1125/1471.htm) · [OSM v1](https://www.openstreetmap.org/way/1328587635/history/1)，`12292002852 / 12292002868 → 12292002872 / 12292002890` |
| `builtin:cn-nchu-qianhu-track` | 南昌航空大学 · 前湖校区田径场 | 28.65745° N，115.82634° E，359° | [南昌航空大学前湖田径场校方影像](https://www.nchu.edu.cn/xxgk/xyfg/content_17089) · [OSM v1](https://www.openstreetmap.org/way/1391414502/history/1)，`12879458138 / 12879458145 → 12879458141 / 12879458142` |
| `builtin:cn-nchu-shanghailu-track` | 南昌航空大学 · 上海路校区田径场 | 28.66015° N，115.93694° E，357° | [上海路校区校方地点表](https://www.nchu.edu.cn/xwzx/xngg/content_44319) · [OSM v2](https://www.openstreetmap.org/way/753173118/history/2)，`7037502284 / 7037503185 → 7037503186 / 7037502283` |
| `builtin:cn-nuaa-jiangjunlu-east-track` | 南京航空航天大学 · 将军路校区东田径场 | 31.93862° N，118.78984° E，350° | [南航场馆表（将军路东、西操场及慧园）](https://sport.nuaa.edu.cn/_upload/article/files/ec/8b/7dbda94544cd81ccbd4629aeb7e7/51437a9c-d4d2-4b34-bc3e-4b69c3f5c770.pdf) · [OSM v3](https://www.openstreetmap.org/way/255624171/history/3)，`2613002703 / 2613002702 → 2613002704 / 2613002705` |
| `builtin:cn-nuaa-jiangjunlu-huiyuan-pitch` | 南京航空航天大学 · 将军路校区慧园足球场 | 31.94132° N，118.78614° E，346° | [南航场馆表（将军路东、西操场及慧园）](https://sport.nuaa.edu.cn/_upload/article/files/ec/8b/7dbda94544cd81ccbd4629aeb7e7/51437a9c-d4d2-4b34-bc3e-4b69c3f5c770.pdf) · [OSM v3](https://www.openstreetmap.org/way/521839887/history/3)，`5083988023 / 5083988024 → 5083988025 / 5083988022` |
| `builtin:cn-nuaa-jiangjunlu-west-track` | 南京航空航天大学 · 将军路校区西田径场 | 31.94104° N，118.78195° E，347° | [南航场馆表（将军路东、西操场及慧园）](https://sport.nuaa.edu.cn/_upload/article/files/ec/8b/7dbda94544cd81ccbd4629aeb7e7/51437a9c-d4d2-4b34-bc3e-4b69c3f5c770.pdf) · [OSM v1](https://www.openstreetmap.org/way/256120067/history/1)，`2618162059 / 2618162061 → 2618162058 / 2618162056` |
| `builtin:cn-nuaa-minggugong-track` | 南京航空航天大学 · 明故宫校区田径场 | 32.03468° N，118.81377° E，277° | [南航体育部场馆目录](https://sport.nuaa.edu.cn/14226/list.htm) · [OSM v2](https://www.openstreetmap.org/way/94496824/history/2)，`1097657731 / 1097657611 → 1097657764 / 1097657662` |
| `builtin:cn-nuaa-tianmuhu-east-track` | 南京航空航天大学 · 天目湖校区东田径场 | 31.37164° N，119.48394° E，000° | [南航体育部场馆目录](https://sport.nuaa.edu.cn/14226/list.htm) · EOX 窗口 `119.473,31.369,119.486,31.378`，`715,549`、`715,652` |
| `builtin:cn-nwpu-changan-xingtianyuan-track` | 西北工业大学 · 长安校区星天苑田径场 | 34.03383° N，108.75664° E，000° | [西工大校园地图及体育部名录](https://www.nwpu.edu.cn/info/1047/1051.htm) · EOX 窗口 `108.7542,34.0199,108.7673,34.0396`，`158,228`、`157,269` |
| `builtin:cn-nwpu-changan-yuntianyuan-track` | 西北工业大学 · 长安校区云天苑田径场 | 34.03814° N，108.76436° E，000° | [西工大校园地图及体育部名录](https://www.nwpu.edu.cn/info/1047/1051.htm) · EOX 窗口 `108.7542,34.0199,108.7673,34.0396`，`659,42`、`658,83` |
| `builtin:cn-nwpu-taicang-stadium` | 西北工业大学 · 太仓智汇港体育场 | 31.48983° N，121.16085° E，057° | [西工大民航学院赛场报道](https://minhang.nwpu.edu.cn/info/1016/11263.htm) · [OSM v1](https://www.openstreetmap.org/way/1154643730/history/1)，`10738322236 / 10738322237 → 10738322238 / 10738322239` |
| `builtin:cn-nwpu-youyi-track` | 西北工业大学 · 友谊校区田径场 | 34.24800° N，108.91417° E，000° | [西工大校园地图及体育部名录](https://www.nwpu.edu.cn/info/1047/1051.htm) · [OSM v1](https://www.openstreetmap.org/way/988902348/history/1)，`9140213470 / 9140213471 → 9140213472 / 9140213473` |
| `builtin:cn-sau-south-pitch` | 沈阳航空航天大学 · 南区足球场 | 41.92092° N，123.40056° E，001° | [沈航场馆管理中心目录](https://gzc.sau.edu.cn/cgfc/cgzxjj.htm) · [OSM v2](https://www.openstreetmap.org/way/805924587/history/2)，`9266869740 / 7536565794 → 7536565795 / 9266869745` |
| `builtin:cn-sau-stadium` | 沈阳航空航天大学 · 体育场 | 41.92632° N，123.40193° E，001° | [沈航资产处体育场](https://gzc.sau.edu.cn/info/1096/1309.htm) · [OSM v1](https://www.openstreetmap.org/way/1004353567/history/1)，`9266885975 / 9266885957 → 9266885974 / 9266885948` |
| `builtin:cn-xaau-lianhu-track` | 西安航空学院 · 莲湖校区田径场 | 34.26450° N，108.88925° E，000° | [西安航空学院两校区田径运动场军训报道及校园图](https://www.xaau.edu.cn/info/1014/12522.htm) · EOX 窗口 `108.8849,34.2624,108.8906,34.2662`，`648,274`、`649,485` |
| `builtin:cn-xaau-yanliang-track` | 西安航空学院 · 阎良校区田径场 | 34.62994° N，109.20871° E，355° | [西安航空学院阎良校区运动场](https://70.xaau.edu.cn/info/1024/1093.htm) · [Sentinel‑2](https://earth-search.aws.element84.com/v1/collections/sentinel-2-l2a/items/S2A_49SCU_20261006_1_L2A)，`3579,6648`、`3580,6658` |
| `builtin:cn-hengyang-dapu` | 2024 CADC 湖南站 · 衡阳大浦通用机场 | 27.01817° N，112.76603° E，359° | [体育总局竞赛通知](https://www.sport.gov.cn/hgzx/n14912/n14914/n14923/c28015070/content.html) · [OSM v3](https://www.openstreetmap.org/way/1207981082/history/3)，`11192965541 → 11192965540` |
| `builtin:cn-nanjing-dajiaochang-runway-park` | 2026 CUADC 东部赛区 · 南京大校场跑道公园 | 31.99643° N，118.81250° E，060° | [联合主办方东部赛区报道](https://www.jshkht.cn/article/61_6150_0_2380018.html) · [Sentinel‑2](https://earth-search.aws.element84.com/v1/collections/sentinel-2-l2a/items/S2B_50SPA_20261007_0_L2A)，`7101,5865`、`7142,5839` |

## 赛事与校园核对范围

全国总决赛覆盖 2022–2026 年。2022 两项在线举行，无统一线下场地。2023 CADC 开慧、2023–2024 CUADC 帅村、2024 CADC 巴中五谷街 A 场、2025 CUADC 德清、2026 CADC 骆岗及 2026 CUADC 凤鸣见上表。合工大翡翠湖使用室内馆的组别与室外的梦想大草坪分别记录。分站按赛事、赛区和年份标注。 [2022 CADC 主办方报道](https://www.sport.gov.cn/n20001280/n20001265/n20067533/c26529117/content.html) · [2022 CUADC 承办方报道](https://news.xjtu.edu.cn/info/1033/190469.htm)

| 尚待补证的赛场 | 已确认的范围 | 补证所需 |
| --- | --- | --- |
| 2024 CADC 全国总决赛，巴中市体育中心 B、C 场 | 赛事报道将两场都列在巴中市体育中心。 [地方分场报道](https://www.sohu.com/a/815176358_121106884) | 可区分 B、C 各组实际室内外场地的场馆图，以及相应室外参考面的长轴。 |
| 2025 CADC 全国总决赛，崇礼翠云山 | 主办方日程列 A 为气膜馆外侧空地，B 为室内气膜馆，C 为大型停车场。公开报道提供室内比赛画面和室外参赛照片，室外照片缺少足以唯一比对的固定地标。 [体育总局通知与日程](https://www.sport.gov.cn/hgzx/n14912/n14914/n14923/c29090075/content.html) · [河北广电现场报道](https://web.cmc.hebtv.com/cms/rmt0336/0/0rmhlm/qy/hblyTV/lxhb/12057287.shtml) · [四川轻化工大学参赛照片](https://webadm.suse.edu.cn/_s60/2025/1027/c2707a201888/page.psp) | 能区分度假区两个气膜馆及多个停车区的赛事现场平面图，或能与卫星图地标逐一对应的 A、C 外场影像。 |

| 学校 | 学校公开资料确认的校区与场地普查 |
| --- | --- |
| 北京航空航天大学 | 学院路、沙河、杭州国际校园均有操场记录。校内飞机展示场地单独登记为校园展陈。 [北航校区名录](https://global.buaa.edu.cn/info/1132/1529.htm) |
| 南京航空航天大学 | 明故宫、将军路、天目湖均有操场记录。天目湖目录中的飞行员训练场缺少可唯一对应的航空起降面。 [南航体育部](https://sport.nuaa.edu.cn/14226/list.htm) · [南航校园地图](https://map.nuaa.edu.cn/m/) |
| 西北工业大学 | 友谊、长安、太仓智汇港均有操场记录。长安按校园图分别定位星天苑和云天苑。 [西工大校区规划](https://fazhan.nwpu.edu.cn/info/1321/8571.htm) · [长安校区图](https://www.nwpu.edu.cn/info/1047/1051.htm) · [太仓体育场](https://minhang.nwpu.edu.cn/info/1016/11263.htm) |
| 南昌航空大学 | 前湖、上海路均有田径场记录。前湖航空文化广场兼有退役飞机展陈和临时航模活动，固定起降区尚未获证。航空城校区的招生地址已确认，运动大场或教学飞行地块仍缺少校内位置图。 [研究生招生简章](https://yjs.nchu.edu.cn/xwdt/tzgg4/zsgg/content_196362) · [航空城规划核实](https://bnr.nc.gov.cn/ncszrzyj/ghhs/202401/7220809c76704343aff2196117f44e1a.shtml) · [学校关于展陈的说明](https://www.nchu.edu.cn/xwzx/chyw/content_49132) · [校团委现场活动](https://tuanwei.nchu.edu.cn/qndt/chtx/content_192499) |
| 沈阳航空航天大学 | 沈北校址核对体育场及南区足球场。 [校章](https://www.sau.edu.cn/xxgk/shzc.htm) · [场馆管理中心](https://gzc.sau.edu.cn/cgfc/cgzxjj.htm) |
| 中国民航大学 | 东丽和宁河均有操场记录。东丽北区停机坪的公开用途包括退役飞机科普。学校另列朝阳、呼伦贝尔和石河子训练基地，均属校外。宁河无人飞行器实验室公开线索尚缺固定校内起降面。 [学校简介](https://www.cauc.edu.cn/zhv5/xxgk/xxjj.htm) · [东丽北区科普通知](https://www.cauc.edu.cn/tzb/info/1147/1705.htm) |
| 中国民用航空飞行学院 | 广汉和天府校区均有操场记录。广汉分院机场由学校另列为飞行训练分院。天府校园内影像中的疑似停机坪尚缺校方用途与起降区资料。 [学校章程](https://www.cafuc.edu.cn/__local/1/35/F6/E2356AFA26572DE152CD303331E_E330D404_633DF.pdf) · [学校简介](https://www.cafuc.edu.cn/info/1050/39695.htm) · [天府校园场馆照片](https://www.cafuc.edu.cn/xxgk/xyfg/tfxq/2.htm) |
| 成都航空职业技术大学 | 龙泉驿和新都均有操场记录。无人机产业学院公开证实校内综合试飞实验场用于实操，航空馆位于龙泉驿，仍需能与卫星图唯一匹配的室外试飞区图。 [招生章程](https://www.cap.edu.cn/zsw2022/info/1003/6702.htm) · [试飞实验场报道](https://www.cap.edu.cn/wrj/info/1065/7471.htm) · [龙泉驿航空馆](https://www.cap.edu.cn/info/1441/192131.htm) |
| 西安航空学院 | 莲湖和阎良均有操场记录。阎良停机坪公开用途为航空科普与教学机展陈，尚无固定航模起降面的证据。 [学校章程](https://www.xaau.edu.cn/__local/6/A9/60/5997D52500D5325599335F828D3_6D3890A8_78CBA.pdf) · [校团委社团名单](https://tw.xaau.edu.cn/info/1062/7039.htm) · [阎良教学机](https://www.xaau.edu.cn/info/1014/10403.htm) |

本次核到的校园跑道、停机坪线索均保留在上表作为后续补证记录。没有可唯一复算的校园航空设施进入本批预设。所有校园操场朝向均取操场长轴，供离线仿真初始化。 [Issue #67](https://github.com/reliable-ly0411/TitanPlanner-zh-CN/issues/67)
