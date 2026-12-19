# firefly-borderless-wallpaper

# 蔚来萤火虫车机无边界壁纸制作 Skill（firefly-borderless-wallpaper）

给 **蔚来萤火虫（firefly）** 车机做「无边界破框壁纸」的通用 Agent Skill。

遵循开放的 `SKILL.md` 规范，可以直接装到 **Antigravity、Claude Code、Codex、DeepSeek Harness、WorkBuddy、豆包工作版** 等支持 Skill 的工具里用。

## 解决什么问题

萤火虫车机屏幕是 2.5K（`2560 × 1600`），自定义氛围环壁纸需要一张 `1600 × 1600` 的透明底 PNG，上屏后顶部会被裁掉 `258px`，右侧裁掉 `220px`。

自己做破框壁纸时，几个比较麻烦的点：
- 算不准可见区，人物头部或细节容易被屏幕边裁掉；
- 发丝、宠物毛发、枝叶在白底上抠图容易留白块，换到深色或绿境车机主题下边缘发白；
- 人物直接叠在背景圆上，色温、光线方向对不上，贴图感重；
- 半身像底部手臂截断在透明区里，显得生硬。

这套 Skill 把尺寸规范、抠图修边、破框排版、光影融合和上屏预览串成了一套固定流程，发图和提需求就能让 Agent 按标准一步步出图。

## 主要功能

- **不限画风和主体**：二次元立绘、真人摄影、宠物照片、手办/3D 渲染、车图都支持，按不同画风调整修边和补光方式。
- **底层圆裁切程度可选**：
  - **不裁切**（直径 ~1070px）：整个圆落在屏幕内，适合徽章感或上方破框；
  - **适度裁切**（直径 ~1370px，默认）：顶部和右侧贴着屏幕边裁掉一小段，和原生氛围环一样自然，不显“悬浮贴纸”；
  - **大幅裁切**（直径 ~1530px）：接近满环尺寸，适合大风景背景。
- **破框方向自由组合**：支持上方、左侧、底侧单向破框，或者任意组合（比如左+底、上+左+底）。半身像截断边缘默认贴着圆弧收束，并用贴合背景光源方向的光束过渡，深浅主题都不穿帮。
- **精细抠图与融图**：macOS 下直接调系统 Vision 做前景提取，附带内部误抠填洞、发丝去白边反算（Color Decontamination）、连通域清碎点，以及环境光包裹（Light Wrap）和人脸独立柔和补光。
- **多视图自动出图**：除了最终的 `1600 × 1600` 透明 PNG，还会同步生成参考图样式的裁切关系图、红区检查图，以及深色 / 浅色 / 绿境三种车机底色的 `2560 × 1600` 模拟图，方便上车前先看效果。

## 目录结构

```text
.
├── SKILL.md                           # Skill 主入口
├── config.example.json                # 合成脚本配置模板
├── references/
│   ├── firefly_screen_spec.md         # 2560×1600 屏幕与三档裁切坐标说明
│   ├── lighting_and_matting_guide.md  # 抠图去白边、光影融合与 Python 备选方案
│   └── popout_patterns.md             # 多画风主体、破框方向与收边策略
└── scripts/
    ├── cutout.swift                   # macOS Vision 抠图脚本（免装依赖）
    └── compose_wallpaper.swift        # 读 config.json 的通用合成与预览脚本
```

## 安装方式

把仓库 clone 下来放到对应工具的 skills 目录就行，不需要额外配置：

| 工具 | 放置路径 / 导入方式 |
| :--- | :--- |
| **Antigravity** | 全局：`~/.gemini/config/skills/firefly-borderless-wallpaper/`<br>项目级：`<repo>/.agents/skills/firefly-borderless-wallpaper/` |
| **Claude Code** | 全局：`~/.claude/skills/firefly-borderless-wallpaper/`<br>项目级：`<repo>/.claude/skills/firefly-borderless-wallpaper/` |
| **Codex** | 全局：`~/.codex/skills/firefly-borderless-wallpaper/`<br>项目级：`<repo>/.agents/skills/firefly-borderless-wallpaper/` |
| **DeepSeek Harness** | 放入项目 `.agents/skills/firefly-borderless-wallpaper/` 或全局 skills 目录 |
| **WorkBuddy / 豆包工作版** | 在技能管理里直接填 GitHub 地址导入，或把仓库打包成 `.zip` 上传（确保根目录有 `SKILL.md`） |

## 怎么用

装好之后，直接在对话里发素材提需求即可，比如：

> 用这张二次元图做张萤火虫无边界壁纸，背景参考这张教堂图，底层圆适度裁切，让花束和左边头发破框，最后出深色和绿境的上车预览。

> 拿这张猫的照片做萤火虫壁纸，背景用浅蓝天空，底层圆不要裁切，猫耳朵从上面破框、尾巴从左边破框。

## 运行环境说明

- **macOS**：`scripts/` 下的 Swift 脚本直接调用系统自带的 `swiftc`、Vision 和 CoreGraphics，不用装任何 Python 包。
- **Linux / Windows**：没有 Swift 环境时，Agent 会按 `references/lighting_and_matting_guide.md` 里的说明自动切到 Python（`rembg` + `Pillow` + `NumPy`）跑同一套流程。

## License

MIT
