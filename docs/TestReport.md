# `fps jk test` 自动化与打包验证测试报告（TestReport）

> **测试工程**：`G:\fps作业\ClaudeDev\`  
> **构建版本**：Unity `6000.6.0f1`（URP `17.6.0` / StandaloneWindows64 / Direct3D11）  
> **测试产物**：`G:\fps作业\ClaudeDev\Build\肖铭科 fps jk test.exe`（构建结果：`AIRRAIL_BUILD Succeeded bytes=105425057 errors=0`）  
> **测试日期**：2026-12-21

---

## 一、全量自动化 `-airQA` 实机测试结果（`qa_run.log`）

执行命令：`肖铭科 fps jk test.exe -airQA -logoutCheck -screen-fullscreen 0 -screen-width 1280 -screen-height 720`  
退出码：`QA_EXIT=0`｜总失败项：**0**｜运行时异常（Exception / NullReference）：**0**

| 序号 | 测试项 | 对应检查标识 | 实测结果 |
|---:|---|---|---|
| 1 | 账号注册（PBKDF2-SHA256 离线档案） | `CHECK_OK register` | ✅ 通过 |
| 2 | 重复注册拦截 | `CHECK_OK duplicate` | ✅ 通过 |
| 3 | 错误密码拦截 | `CHECK_OK wrong-password` | ✅ 通过 |
| 4 | 正确登录与场景跳转（Terminal → Campus） | `CHECK_OK login` / `AIRRAIL_READY Campus` | ✅ 通过 |
| 5 | 初始状态复位（HP/弹药/击杀/状态） | `CHECK_OK state-reset` | ✅ 通过 |
| 6 | 5 大校园地标传送与碰撞/落水安全校验 | `CHECK_OK visit-1` ~ `visit-5` | ✅ 通过 |
| 7 | 玩家移动控制器响应 | `CHECK_OK controller` | ✅ 通过 |
| 8 | **冲刺滑铲（高度压低 + 速度维持）** | `CHECK_OK slide` | ✅ 通过 |
| 9 | **墙面奔跑（侧墙探测 + 切向滑行）** | `CHECK_OK wall-run` | ✅ 通过 |
| 10 | **独立开镜（ADS 视场缩放）** | `CHECK_OK ads` | ✅ 通过 |
| 11 | **三路音频音量调节（Master/SFX/BGM）** | `CHECK_OK audio-volumes` | ✅ 通过 |
| 12 | 空目标抓钩拒绝 | `CHECK_OK reject-empty-hook` | ✅ 通过 |
| 13 | 落水保护自动回岸 | `CHECK_OK lake-return` | ✅ 通过 |
| 14 | 步枪射击与换弹复位 | `CHECK_OK reload` | ✅ 通过 |
| 15 | 激光连续伤害命中 | `CHECK_OK beam-hit` | ✅ 通过 |
| 16 | 激光过热熔断与散热恢复 | `CHECK_OK thermal-cutout` / `thermal-reset` | ✅ 通过 |
| 17 | 失败逻辑与结算场景跳转（Campus → Debrief） | `DEBRIEF result=False` | ✅ 通过 |
| 18 | 重玩逻辑（Debrief → Campus 完整重置） | `CHECK_OK replay` | ✅ 通过 |
| 19 | 步枪清波推进（含高速/巡逻无人机） | `CHECK_OK rifle-wave` | ✅ 通过 |
| 20 | 掩体阻挡直射校验 | `CHECK_OK cover-stops-shot` | ✅ 通过 |
| 21 | 榴弹抛物线预览、碰撞反弹与拐角击杀 | `CHECK_OK grenade-bank 2/1` | ✅ 通过 |
| 22 | 抓钩附着与飞越障碍墙 | `CHECK_OK attach` / `clear-wall` | ✅ 通过 |
| 23 | 抵达停机坪并登机（`E` 键） | `CHECK_OK reach-dock` / `board` | ✅ 通过 |
| 24 | **退出机甲与再次登机** | `CHECK_OK mecha-exit` / `mecha-reboard` | ✅ 通过 |
| 25 | 机甲重型移动 | `CHECK_OK drive` | ✅ 通过 |
| 26 | 制导导弹防空锁校验 | `CHECK_OK no-lock-in-sky` | ✅ 通过 |
| 27 | 机甲导弹 + 双联机炮击毁全波次及 Boss 获胜 | `CHECK_OK win`（Pass 1: 55.66 FPS / Pass 2: 59.17 FPS，60 帧自动限帧） | ✅ 通过 |
| 28 | 胜利结算退出登录返回 Terminal | `QA_FINISHED` / `LOGOUT_OK` | ✅ 通过 |

---

## 二、压缩包解压 + 中文空格路径实测（`qa_unzip.log`）

- **测试方式**：将打包生成的 `G:\fps作业\ClaudeDev\Delivery\肖铭科 fps jk test.zip`（39.70 MB，186 文件，已排除 `*DontShip*` 目录）完整解压至含中文与空格的全新目录 `G:\fps作业\ClaudeDev\QA_Unzip\中文 空格测试\`，并运行 `-airQA -short -logoutCheck`。
- **实测结果**：`UNZIP_RUN_EXIT=0`，全部 `register / duplicate / wrong-password / login / state-reset / replay / rifle-wave / cover-stops-shot / grenade-bank / attach / clear-wall / reach-dock / board / mecha-exit / mecha-reboard / drive / no-lock-in-sky / win / QA_FINISHED` 全部通过，平均帧率 `55.57 FPS`（60 帧自动测试限帧下）。

---

## 三、交付压缩包状态与明确声明

| 文件 | 路径 | 体积 | 状态 |
|---|---|---:|---|
| 可执行游戏包 | `G:\fps作业\ClaudeDev\Delivery\肖铭科 fps jk test.zip` | **39.70 MB** | ✅ 已生成并完成中文空格路径解压运行实测 |
| Unity 工程包 | `G:\fps作业\ClaudeDev\Delivery\工程包.zip` | **286.92 MB** | ✅ 已生成（含 `Assets`、`Packages`、`ProjectSettings`，原始 `Assets` 328.1 MB < 500 MB） |
| 期末提交总包 | `G:\fps作业\ClaudeDev\Delivery\肖铭科 fps jk test 期末作业.zip` | **326.61 MB** | ⚠️ 已含前两项；待 Gemini 交付最终 `游戏说明书.pdf` 后重新运行 `package_submission.py` 自动打入 |

### 诚实边界与已知观察项
1. **未声称真实跨电脑测试**：所有运行验证均在本机 Windows 11 环境完成（包含独立解压路径与中文空格路径），**尚未在另一台物理电脑上实测**，不得宣称已完成真实跨机测试。
2. **已知微调项（非阻塞）**：在实机截图 `QA/cockpit.png` 中观察到，机甲驾驶模式且精英 Boss 存活时，顶部“机甲火控标题条”与“Boss 血条”有约 20px 垂直轻微重叠，后续合入最终场景与说明书前可将 `Display.cs` 中 Boss 血条 Y 坐标在 `riding` 模式下微调下移至 `y = 58` 即可消除。
3. **外部场景与模型接入**：`CampusWorld` 与 `Hardware` 已预留 `CodexCampusRoot` / `Resources/Prefabs/CampusSceneOverride` / `R07_Weapon` / `M03_Mecha` 无缝替换钩子，待 Codex 场景与 Gemini 装备模型到位后可直接替换验证。
