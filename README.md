# 蔚来萤火虫（firefly）自定义拉花 & 《妮姬》玛丽安痛车

自己给萤火虫车机 3D 车模做自定义拉花，前前后后改了十版，把车机识别失败、车灯和摄像头遮挡、车顶文字方向反了、斜边锯齿发毛这些坑全踩了一遍，最后才算做出这一套自己比较满意的玛丽安花嫁痛车。

东西都整理放这儿了，**不藏着掖着**：
- **只想换涂装的车主**：直接下成品图传进车机就行，1 分钟搞定。
- **想用别的二次元老婆/自定义图案的**：仓库里已经按通用规范打包好了全套 Skill、避坑坐标和高清处理脚本，兼容 Antigravity、Claude Code、Cursor、Codex 等主流 AI 工具，复制一段话给你的 AI 就能帮你接着画。

> 觉得有用顺手点个右上角 **Star ⭐**，后面有新涂装或者测出更准的接缝坐标都会直接更新在这里。

---

## 成品长这样（玛丽安·Last Affection 花嫁 v10）

![玛丽安花嫁痛车v10成品](examples/marian-bridal-itasha/previews/firefly_marian_v10_1024.png)

仓库里同时放了两张图：
- **标准版 1024px**：[`firefly_marian_v10_1024.png`](examples/marian-bridal-itasha/previews/firefly_marian_v10_1024.png)（按官方模板尺寸做的，稳妥不报错）
- **高清版 2048px**：[`firefly_marian_v10_2048.png`](examples/marian-bridal-itasha/previews/firefly_marian_v10_2048.png)（清晰度高一截，如果车机没卡死 1024 分辨率建议优先试这张）

| 车身各部位拆开看 | 边缘抗锯齿前后对比 |
| :---: | :---: |
| ![车身各部位拆开看](examples/marian-bridal-itasha/previews/firefly_marian_parts_sheet.png) | ![边缘抗锯齿对比](examples/marian-bridal-itasha/previews/firefly_marian_v10_edge_compare.png) |

---

## 车主怎么直接用（不用懂代码）

1. 去右侧 **Releases**（或者点进 [`examples/marian-bridal-itasha/previews/`](examples/marian-bridal-itasha/previews/)），把 `firefly_marian_v10_1024.png` 和 `firefly_marian_v10_2048.png` 保存到手机或 U 盘。
2. 打开萤火虫 App / 车机里的自定义拉花上传进去即可（先试 2048，不行就用 1024）。
3. 模板外面的灰底一个像素都没动过，实车录屏挨个角度查过遮挡了，放心用。

---

## 为什么折腾了十版（想自己画千万避开这些坑）

官方给的 `1024x1024` 模板看着只是 25 块白底，真套进车机 3D 模型里全是坑：

1. **灰底 `#ECEDF1` 千千万万别碰**
   外围灰底是车机拿来识别边界的。哪怕边缘多了一点半透明羽化、杂色，车机要么直接提示拉花识别不了，要么车身一圈白边泛灰非常难看。
2. **纸上看着空的地方，实车上全是遮挡**
   前脸和尾部的**黑色贯通灯条**是 3D 扣在最外层的，贴纸放太靠灯框就会被拦腰截断；还有**前翼子板摄像头、隐藏门把手、鲨鱼鳍、后牌照框和车标**，都会实打实吃掉图案。具体能画和不能碰的像素区间全标在 [`uv-and-3d-occlusions.md`](skills/firefly-custom-livery/references/uv-and-3d-occlusions.md) 里，照着留白就行。
3. **车顶的字要反着排**
   在平面模板上把字“正着写”，进车机后从车尾往车头看全都是倒的或者歪在侧面；车头机盖和车顶的阅读方向正好相反。
4. **直接在 1024px 上画必糊、必有狗牙**
   萤火虫很多块白区边界是大弧度斜切线条，直接在 1024 上硬画再斜着贴图，边缘锯齿很明显。这套流程都是先在 **4096×4096 画完再 Lanczos-3 缩下来**，顺带沿着轮廓切线做一次边缘平滑，肉眼看着干净很多。
5. **痛车别直接拿整张壁纸硬塞**
   方形壁纸直接贴进白框里会有一股很生硬的拼贴感。把角色抠出来加一层细白边，下面垫一层斜切大号英文描边字 + 手写花体字，再用斜线几何色带串一下左右车身，实车观感一下子就出来了。

---

## 自己换别的角色怎么做？（傻瓜式教程）

仓库把整个 Skill 放在通用的 `skills/firefly-custom-livery/` 下，还附带了根目录 [`AGENTS.md`](AGENTS.md) 和 `_agents/skills.json`，没有任何点号隐藏目录——不管你是用 Antigravity、Claude Code、Cursor、Codex 还是其他 AI 助手，拿过来就能直接认。

### 最省事的方法：复制下面这段话发给你的 AI 工具

把仓库地址（或你下载到本地的文件夹路径）配上下面的提示词，**整段复制发给你的 AI**：

```text
请帮我安装并使用蔚来萤火虫自定义拉花技能：
仓库地址：https://github.com/MoonByulE9/firefly-custom-livery （如果是本地文件夹就直接用我给你的路径）

1. 把仓库里的 skills/firefly-custom-livery/ 安装成我当前 AI 工具能识别的 skill（比如放进对应的全局 skills 目录，或者打开工作区直接加载 _agents/skills.json / AGENTS.md）；
2. 先读里面的 SKILL.md 和 references/ 下面的所有避坑文档，记住 3D 遮挡红区、灰底 #ECEDF1 保护规则和 4K 超采样流程；
3. 装好后先别急着出图，告诉我安装成功了，然后问我想做什么角色/主题、有没有参考图、喜欢什么配色，再一步步帮我做出 1024 和 2048 两个版本，并用 Verify-FireflyMask.ps1 校验通过。
```

### 用 `skills` CLI 一键装（Claude Code / Cursor / Codex 等通用）

如果你电脑平时跑开源 Skill 工具链，也可以直接一条命令把技能装进全局：

```powershell
npx skills add MoonByulE9/firefly-custom-livery
```

---

### 如果你想自己手动跑 Windows 脚本

仓库里的脚本全基于 Windows 自带 PowerShell + .NET GDI+，拿来就能跑：

1. **角色白底抠图 / WebP 透明提取**：
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\skills\firefly-custom-livery\scripts\Extract-SpriteCutout.ps1 `
     -InputPath .\你的原图.jpg `
     -OutputPath .\抠好的透明图.png `
     -Mode WhiteFlood
   ```
2. **用 `FireflyLiveryCore.cs` 编译出 4K 超采样成品**：
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\skills\firefly-custom-livery\scripts\Build-FireflyLivery.ps1 `
     -SourceCs .\MyFireflyLivery.cs `
     -EntryType MyFireflyLivery
   ```
3. **导车机前先跑一次像素校验（确认灰底没破、没有漏白边）**：
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\skills\firefly-custom-livery\scripts\Verify-FireflyMask.ps1 `
     -Output1024Path .\out_1024.png `
     -Output2048Path .\out_2048.png
   ```

---

## 仓库里面都有啥

```text
firefly-custom-livery/
├── README.md
├── AGENTS.md                             # 通用 AI 工具入口说明
├── _agents/skills.json                   # Antigravity 免隐藏目录自动挂载配置
├── skills/firefly-custom-livery/         # 通用标准 Skill 包（所有工具可直接识别/网页可拖）
│   ├── SKILL.md                          # Skill 主指南
│   ├── references/
│   │   ├── uv-and-3d-occlusions.md       # 25 块可画区坐标 + 实车遮挡红区图谱
│   │   ├── itasha-design-guide.md        # 痛车双层文字、朝向与构图经验
│   │   └── rendering-and-aa.md           # 4K 超采样、曲线抗锯齿与 WebP 原理
│   ├── resources/
│   │   ├── firefly_uv_template_1024.jpg  # 萤火虫官方 1024 UV 模板
│   │   └── FireflyLiveryCore.cs          # 4K 渲染、字体描边、平滑抗锯齿 C# 库
│   └── scripts/                          # 抠图 / 编译渲染 / 像素校验脚本
└── examples/marian-bridal-itasha/
    ├── render_livery_v10.cs              # 玛丽安花嫁 v10 完整源码
    ├── build_livery_v10.ps1
    └── previews/                         # 成品 PNG 放这儿
```

---

> 图里的角色立绘和技能元素来自《胜利女神：妮姬》（NIKKE），纯属个人车机审美折腾分享，别拿去做商用。如果哪天你也捏出好看的涂装或者发现哪块遮挡有偏差，欢迎提个 Issue 或 PR 一起补全。
