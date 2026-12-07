# 街角便利店 · Conbini Rush

仓库包含 Unity 版和网页版便利店游戏。

## Unity 版

在 Unity Hub 添加 `conbini-unity/`，等待导入完成，执行菜单 `Conbini > Initialize or Open Store`，然后点击 Play。

项目原始版本为 Unity 6000.0.25f1。本机安装了 6000.4.6f1，兼容性尚待实际编译验证。运行前需在 Unity Hub 激活有效许可证。

详见 [Unity README](conbini-unity/README.md) 和 [美术说明](conbini-unity/ART_V02.md)。本地下载的 Kenney 资源位于 `conbini-unity/Assets/ThirdParty/`，各包附带来源与许可证。

## 网页版

需要 Node.js 20 或以上：

```sh
npm install
npm run dev
npm run build
npm run preview
```

默认首页与 `conbini.html` 为独立网页版；`conbini-rush/index.html` 为带素材导入功能的版本，其资源要求见 [资源说明](conbini-rush/assets/README.md)。网页引擎通过 CDN 加载，需要网络连接。

Unity 存档和浏览器存档相互独立。清理旧项目文件不会清除现有便利店存档。
