# 无尽之种：巨人之上 — 0.1 原型

静态浏览器游戏，直接打开 index.html 或使用 GitHub Pages。无安装依赖。

操作：WASD/方向键/点击地面移动；空格或按住攻击按钮战斗；探索窗口可自动走向区域。种植后可采集、培育，树高解锁区域。技能无前置条件，购买守护契约后开启自动重复战斗。击败巨人后在世界窗口转生。

架构：data.js 数据配置；engine.js 纯数值逻辑；scene.js Canvas 等距2.5D渲染；app.js 交互与存档；style.css HUD与弹窗。

测试：node test.js。当前为第一阶段原型，45项科技、10个世界配置与基础转生，十世界共享区域模板；世界独有机制、完整内容量、600技能、完整音频与3D模型、平衡测试尚待迭代。旧游泳版本保留在 archive/swimming-v0.3.5 分支，存档键独立。


## V0.5 visual tools milestone
Tool UI: visual.js, visual.css. Original save key and core engine retained. Five new one-time tools are real ENGINE skills, with existing capacity enhancements unchanged. Assets indexed in assets/index.json. The generated atlas is split into 512px WebP canvases (native object detail approx 310px); other images are isolated concept-art crops. Well sprite and ground textures are separate canvas objects. Full independent village background, additional character animation and full 3D scene are still pending.
