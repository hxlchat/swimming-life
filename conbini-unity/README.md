# 街角便利店 · Conbini Rush — Unity V0.1 migration

这是从 test/conbini-rush-v021 的 8c2e81604a679d8387e19486041313dd18cd6eca 派生的独立 Unity 迁移工程。原有 conbini-rush/index.html、旧存档以及主分支不被修改。不要把这个目录部署为静态网页。

## 打开及运行
1. 在 Unity Hub 中安装 Unity 6.0 LTS（项目版本记录为 6000.0.25f1；推荐使用同一 LTS 系列的受支持补丁版本）。手机发布时选装对应 Android/iOS 构建模块，网页发布选装 Web Build Support。
2. 克隆仓库并切换 unity-rebuild 分支。Unity Hub > Add > Add project from disk，选择仓库中的 conbini-unity 文件夹，而不是整个仓库根目录。
3. 等待 Package Manager 导入 URP 17.0.3 与 Input System 1.11.2。若出现 Input System 启用提示，选择启用并重启编辑器；也可在 Project Settings > Player > Active Input Handling 中选 Input System Package (New) / Both。
4. 菜单 Conbini > Initialize or Open Store：生成并启用 URP 资源、场景、构建场景列表。不要直接在初始空场景点击 Play。
5. 点击 Play。桌面用 WASD / 方向键，鼠标按住拖动也可；手机在场景区域单指按住拖动，松手即停止。不使用点击地面寻路。
6. 可运行 Conbini > Run Economy Smoke Tests。Console 将显示成功或明确异常。
7. 如需发布，在 Unity Build Profiles 选目标平台再 Build；网页需要 Unity Web 构建产物，旧 Vercel/Babylon 页面不能直接运行此 C# 工程。

## 首次迁移的核心规则
- 初始 0 元、容量 5；牛奶 12 元，解锁冰淇淋 150 元后售价 20 元；每种货架容量 12。
- 仓库取货、货架补货、收银均由靠近触发，每 0.19 秒操作一次。
- 顾客每 2.3 秒尝试生成，上限 8 人；购物后按顺序排队，结账后跳跃再离店。
- 容量升级 cap*10、每次加 3、上限 20；速度 55+45*等级、上限 6；自动补货员 100 元。
- 复用了原有店铺位置和碰撞矩形，迁移为 C# 网格路径搜索；新增队列转角，减少尾部重叠。尚未迁移到 NavMesh/AI Navigation。
- 独立 PlayerPrefs 存档 conbini-unity-v1；旧浏览器 LocalStorage 不会自动迁移。
- 近距离提示、补货后自动消失；不保留大块遮挡人物的提示文字。临时英文界面避免默认字体缺少中文字符。

## 美术资源
目前为程序生成的卡通占位模型，并非正式美术完成版。原分支 assets/README.md 说明 Mini Shop 2.1 / Food Kit 的二进制未上传；本次不假设 ZIP 已存在。
将有授权的 Kenney FBX 模型导入 Assets/Art（GLB 需要合适的导入插件），制作 Prefab，配置本工程 Conbini Game Inspector 的 playerPrefab、workerPrefab、customerPrefabs、milkPrefab、iceCreamPrefab。模型约定 +Z 为正前方，可通过 importedFacingOffset 调整朝向。Animator 控制器可用 float Speed、bool Carry；没有提供完整正式骨骼动画和 IK。程序化场景仍在运行时生成，下一阶段改成可编辑的独立场景 Prefab。正式货架、收银台、商品材质仍需资产替换。

## 验证及后续
- 已写入独立 Unity 工程、C# 库存与经济、3D 场景、角色控制、顾客状态机、寻路、收银、员工、存档、编辑器初始化和经济冒烟测试代码。
- 当前远程环境未运行 Unity Editor，未通过 Unity 编译、真实触屏测试、自动测试执行或构建，不提供已验证的试玩 URL。
- 验收顺序：Console 无编译错误 -> 运行经济冒烟测试 -> 单指移动与人物朝向 -> 取 5 件牛奶 -> 补货 -> 客人购物排队 -> 收银加 12 元并跳跃 -> 解锁升级 -> 重启检查存档 -> 手机/Web 实机构建。
- 进入正式美术阶段前，先保证上述玩法在 Unity 中实际运行。
