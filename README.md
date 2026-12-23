# 《江科·空轨》 (`fps jk test`)

> **基于江西科技学院校园实景的 Unity 6 第一人称立体机动与科幻机甲射击游戏**  
> 课程：《虚拟现实引擎技术》 ｜ 作者：肖铭科 ｜ 引擎：Unity `6000.6.0f1` (URP / Windows PC)

---

## 🎮 直接试玩（Windows PC 成品）

不想配置 Unity 环境？可直接前往本仓库右侧 **[Releases (`v1.0`)](https://github.com/wanatt/fps-jk-test/releases/tag/v1.0)** 下载 `fps-jk-test-v1.0-win64.zip`（约 72.5 MB），解压后双击 `肖铭科 fps jk test.exe` 即可运行（包含完整精细校园场景与全量树木资产）。

---

## 📸 实机画面预览

| 校园求真湖与蓝天阁实景 | 抓钩立体机动与墙面跑酷 |
| :---: | :---: |
| ![校园求真湖与蓝天阁](docs/screenshots/explore.png) | ![抓钩立体机动](docs/screenshots/hook.png) |

| 「岩隼 M-03」机甲第一人称驾驶舱 | 激光武器与多波次无人机作战 |
| :---: | :---: |
| ![机甲驾驶舱](docs/screenshots/cockpit.png) | ![激光与无人机战斗](docs/screenshots/beam.png) |

---

## ✨ 核心特色与玩法

- **江西科技学院校园实景还原**：涵盖南门、图书馆、求真湖、湖心岛与蓝天阁、石拱桥、运动场、教学楼与宿舍区，结合春末午后自然光影（URP 4K HDRI + 实时水面反射/波纹着色器）。
- **立体机动系统**：自由表面与锚点抓钩摆荡、左右墙面奔跑（Wall-Run）、防单墙连刷蹬墙跳、冲刺滑铲与动态 FOV 速度感反馈。
- **四类近未来科幻武器**：
  - `1` 键：原创 **R-07** 突击步枪（支持独立开镜 ADS、备用弹药与物理抛壳）
  - `2` 键：脉冲激光武器（支持墙面反射与过热冷却）
  - `3` 键：抛物线预测反弹榴弹（实时轨迹线 + 冲击波范围伤害）
  - `4` 键：多目标锁定追踪制导导弹（支持目标丢失重捕与导弹弹道飞行）
- **可驾驶重型战斗机甲（「岩隼 M-03」）**：按 `E` 键随时登机/退舱，配备独立第一人称驾驶舱 HUD、双联重型机炮、肩部追踪导弹、沉重机械脚步震动与损毁紧急弹射。
- **多兵种无人机 AI 与演练流程**：巡逻、高速闪避、重装蓄能与精英 Boss 四类无人机；支持完整 5 阶段演练与 `K` 键课堂快速演示模式。

---

## ⌨️ 基础操作说明

| 按键 | 功能 |
| :--- | :--- |
| `W / A / S / D` | 移动 / 贴墙触发墙面奔跑 |
| `Space` | 跳跃 / 蹬墙跳 / 二段喷射 |
| `Shift` / `C` | 冲刺 / 冲刺滑铲 |
| `鼠标左键` | 开火 / 发射当前武器 |
| `鼠标右键` / `Q` | 发射抓钩进行立体机动 |
| `V` / `鼠标中键` | 步枪开镜瞄准（ADS） |
| `R` | 换弹 |
| `1 / 2 / 3 / 4` | 切换 步枪 / 激光 / 榴弹 / 追踪导弹 |
| `E` | 登上 / 退出「岩隼」战斗机甲 |
| `Tab` / `Esc` | 校园导览地图 / 暂停与音量设置菜单 |
| `K` | 课堂 2–3 分钟快速演示模式 |

---

## 📂 仓库结构

```text
fps-jk-test/
├── Assets/                  # Unity 核心资源（脚本、场景、原创装备模型、CC0/MIT 材质与建筑模型）
│   ├── Scripts/             # 第一人称控制、武器系统、机甲、无人机 AI、UI 与音频控制脚本
│   ├── Editor/              # 自动化构建、QA 测试与场景辅助工具
│   ├── Scenes/              # 主场景（Campus.unity 等）
│   ├── Models/              # 原创科幻武器、机甲、无人机与建筑模型
│   ├── CampusArt/           # 校园景观建筑、水面着色器、CC0/MIT 植被与午后光影配置
│   ├── LibraryLab/          # 江西科技学院图书馆高精度建筑资产
│   └── Resources/           # 音效、BGM、Shader 与校园结构数据
├── Packages/                # Unity Package Manager 依赖清单
├── ProjectSettings/         # Unity 6000.6.0f1 URP 项目设置
├── docs/                    # 课程技术文档、游戏说明书与答辩材料
│   ├── 游戏说明书.pdf
│   ├── 课堂答辩.pptx
│   ├── 课堂讲稿.md
│   ├── 模拟答辩问题.md
│   ├── TechnicalExplanation.md
│   ├── TestReport.md
│   ├── IntegrationContract.md
│   └── screenshots/
├── ATTRIBUTION.md           # 完整第三方开放资源授权与署名声明
└── README.md
```

---

## 🛠️ 本地运行源码（Unity 6000.6.0f1）

1. 使用 **Unity Hub** 打开本仓库根目录（推荐 **Unity `6000.6.0f1`**，Universal Render Pipeline）。
2. 打开主场景 `Assets/Scenes/Campus.unity`，点击 **Play** 即可运行。

> **关于公开仓库版权合规的说明**：  
> 为严格遵守第三方素材许可协议，本公开仓库已自动排除 3 组仅限编译成品/私有工程使用的 BlenderKit Royalty-Free 原始树木网格（`Assets/CampusArt/Willow/` 下的 `Dense`、`Willow`、`Osmanthus`），同时未包含任何校方实景参考照片。其余全部代码、场景建筑、原创装备、CC0 玉兰树/荷花/HDRI/PBR 材质以及 MIT 许可灌木与中远景树均完整保留。如需体验包含全部近景垂柳与桂花树的完整视觉效果，请直接下载 **[Releases (`v1.0`)](https://github.com/wanatt/fps-jk-test/releases/tag/v1.0)** 中的 Windows 成品包。

---

## 📄 版权与致谢

本项目原创代码、文档与原创科幻装备资产由作者 **肖铭科** 完成。所有引入的外部开放资源（Poly Haven CC0、ambientCG CC0、BlenderKit CC0、EZ-Tree MIT、OpenGameArt CC0/CC-BY、SIL OFL 1.1 字体）的详细许可与署名见 [ATTRIBUTION.md](ATTRIBUTION.md) 与 [docs/素材授权清单.md](docs/素材授权清单.md)。
