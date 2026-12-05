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
