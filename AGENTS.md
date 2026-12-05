# 《无尽之种：巨人之上》项目开发指引

在修改本仓库前，阅读并遵循 [endless-seed-development Skill](.agents/skills/endless-seed-development/SKILL.md) 中的完整开发规范。

以用户当前明确任务为范围，不自动执行 Skill 中的后续建议。保留无关功能与现有存档；按用户已授权的提交与发布流程执行。测试、构建、实机验收和部署状态必须如实报告。

## 真3D重构任务

进行用户明确授权的3D迁移阶段前，另须阅读 [endless-seed-3d-migration Skill](.agents/skills/endless-seed-3d-migration/SKILL.md) 中的完整规范。针对3D迁移任务，该规范优先于通用 Skill 中不兼容的2.5D/Phaser技术及美术要求；通用 Skill 中其余适用的要求继续有效。当前2D/2.5D稳定版本不因新增规范而改变。

3D迁移优先采用 Babylon.js + TypeScript + Vite，在独立3D开发分支实施，保留原有业务逻辑、数值和存档。每次只执行用户明确授权的一个阶段，实际运行验证后独立提交并推送测试分支，提供试玩版本供验收；未经用户确认，不开始下一阶段，不合并到稳定分支。

## 3D美术与世界构建

执行已确认的3D场景、模型、巨树、材质或光影任务时，同时阅读 [endless-seed-3d-art-world Skill](.agents/skills/endless-seed-3d-art-world/SKILL.md)。以《Trine 4》的自然奇幻氛围与视觉品质为参考，不复制其角色、地图或素材。采用真实3D模型，统一模型比例、材质和光影；按地面、巨树中层、高层、云层世界、巨人领域构建垂直空间。美术任务不得改变玩法、移动速度、资源消耗、成长数值及技能工具效果。仍须遵守3D迁移 Skill 的独立分支、单阶段开发、实际测试和用户验收要求。

## 专业美术资源获取与接入

执行已授权的3D美术、模型、贴图、材质、环境及工具资源任务时，必须同时阅读 [endless-seed-art-assets Skill](.agents/skills/endless-seed-art-assets/SKILL.md)。优先使用合法授权的高品质现成资源，自动完成免费合规资源的获取与接入；付费须经用户确认。逐项核验商业使用和公开仓库分发权限，维护 ASSET_MANIFEST.md，真实验证画面、性能与交互。此规范不授权自动开始新阶段，不改变现有玩法或稳定版本。
