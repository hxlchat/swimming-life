# 无尽之种：巨人之上 V0.6.1 — 渲染迁移阶段

## 试玩与开发

GitHub Pages 的 `index.html` 为已测试的 Canvas 兼容入口，存档键保持 `endless-seed-save-v1`。

正式目标架构：Phaser 3.90 / TypeScript / Vite / WebGL，1920×1080 设计分辨率，独立素材、Y 深度排序、相机跟随与缩放、远景视差、浇水粒子及加载进度。`game.html` 是新引擎入口，保留 `engine.js`、`data.js`、`guide.js` 和现有 UI/存档，不重写数值系统。WebGL 初始化失败时自动回退 Canvas，页面 `document.documentElement.dataset.renderer` 可查看实际渲染模式。

```sh
npm install
npm run dev
npm test
npm run typecheck
npm run build
npm run preview
```

Vercel 导入 GitHub 仓库即可按 `vercel.json` 安装构建，输出目录 `dist`。Vercel 是不同浏览器来源，首次迁移请从 GitHub Pages 设置导出存档并在 Vercel 导入，LocalStorage 不跨域共享。当前 Vercel 尚未连接。旧版本备份：`archive/seed-v0.5`。

## 资产和交互

`assets/index.json` 记录独立素材。新添房屋、水井、栅栏、人物、四种树木阶段、远山背景与更新的地面纹理，均实际用于渲染；远景和材质为无 UI 的环境局部裁切，不是整张概念图。移动 WASD/方向键/点击；F 在相应地点执行种植、取水或浇水。全屏按钮位于顶部。实际工具购买及升级沿用 V0.5。

## 验证与限制

- `npm test` 通过（种植、浇水、成长、购买、距离限制、引导、战斗、转生及旧存档迁移）。
- Chromium 1920×1080 兼容入口真实交互检查通过（素材以内联方式传输，LocalStorage shim）；新手种植、走到井边取水、回树旁浇水、打开工具窗口。
- TypeScript 源文件语法转译通过；本环境 DNS 无法连接 npm registry，尚未安装 Phaser/Vite，完整 typecheck、Vite 构建、WebGL 浏览器运行尚未验证。不得把兼容入口截图当成 WebGL 截图。
- 正式场景仍缺少独立高清完整远景、溪流与碰撞、角色方向序列帧、完整15阶段树木素材、敌人/BOSS美术、声音及正式光照。当前画面未达到最终参考图验收标准；3小时游戏时长尚未验证。

## V0.6.1 人物移动
8方向各8帧，独立WebP序列条；动画按实际移动距离推进，停止时保持朝向，Shift加速。待机为方向首帧，奔跑暂复用行走帧，尚无独立跑步、攻击或取水动作。Phaser源代码同步接入，正式WebGL构建尚未验证。
