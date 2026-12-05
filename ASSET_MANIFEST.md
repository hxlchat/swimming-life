# ASSET_MANIFEST — 第一人称专业美术专项

## 已导入并实际使用的新增第三方资产

无。本次初审尚未取得二进制文件，不存在新增资产的本地路径、字节数、贴图分辨率或面数实测值。

## 候选清单（不等于已下载）

核验日期：2026-12-05。以下 Poly Haven 资产依据官方 CC0 许可可商用、再分发：https://polyhaven.com/license 。官方资源页已查到；实际下载 URL、哈希、尺寸、大小及格式需取得文件后登记。API 使用条件：https://polyhaven.com/our-api 。

|资源|原始资源页|许可|预定用途|本地文件/尺寸/面数/实际使用|
|---|---|---|---|---|
|Dirt Floor|https://polyhaven.com/a/dirt_floor|CC0|土壤、湿土|未下载；未使用|
|Leafy Grass|https://polyhaven.com/a/leafy_grass|CC0|草地|未下载；未使用|
|Bark Brown 01|https://polyhaven.com/a/bark_brown_01|CC0|树干与根|未下载；未使用|
|Mossy Rock|https://polyhaven.com/a/mossy_rock|CC0|岩石|未下载；未使用|
|Mossy Stone Wall|https://polyhaven.com/a/mossy_stone_wall|CC0|建筑石材|未下载；未使用|
|Rock Moss Set 01|https://polyhaven.com/a/rock_moss_set_01|CC0|岩石模型候选|未下载；未使用|
|Grass Medium 01|https://polyhaven.com/a/grass_medium_01|CC0|草叶模型候选|未下载；未使用|

建议初始贴图采用 1K 源文件；实际运行时尺寸须按现有 CPU/GPU 预算测量后决定。非金属金属度为零；不以程序化噪声冒充下载文件。现有原创程序化资产及旧 2D 资源不计入新增第三方资产清单。

## 导入工具
`scripts/import_polyhaven.py` 已提交。真实成功获取的原始文件将保存在 `fps-preview/pro-art/source/`，生成的 `fps-preview/pro-art-import.json` 包含逐图 URL、许可、尺寸、字节数及 SHA256。该报告仅在至少一个完整材质成功导入后产生，默认视觉状态 pending。当前四套实际请求均 DNS 失败，仍无新增第三方实际使用资产；测试合成图不进入仓库或游戏。

## 2026-12-05：Vercel 专业材质试玩构建成功
- 本地 DNS 仍失败；改用现有 Vercel 项目独立 Preview 构建。首次失败（API Diffuse 字段不兼容），已在 700a227 修复大小写与字段别名。
- 第二次构建 READY，4 套 CC0 材质、20 张 1024×1024 原始贴图共 54,428,121 字节，经官方元数据尺寸/MD5 核验并记录 SHA256；生成 256×256 运行时五层专业纹理（草、土、湿土、石、树皮），零下载失败。
- 试玩地址：https://endless-seed-3d-preview-1k2g51ndw-hxlchat-8425s-projects.vercel.app 。HTTP 200，返回约 5.40MB 自包含 HTML，确认包含游戏及专业材质数据；三段内联脚本 node --check 通过。详细资源记录见 fps-preview/pro-art-import-record.json；原始贴图位于构建工作区，未提交 GitHub，运行时数据随部署 HTML 分发。
- 本地网络限制仍阻止实际浏览器/GPU/性能及交互测试；尚未视觉验收，不计为全部阶段完成。未覆盖原游戏入口、稳定分支或生产域名；独立域名存档不共享，Vercel 预览可能要求登录。
