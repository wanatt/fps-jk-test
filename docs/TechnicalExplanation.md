# `fps jk test` 核心技术实现与难点解析（TechnicalExplanation）

> **作者**：肖铭科  
> **工程目录**：`G:\fps作业\ClaudeDev\`（Unity `6000.6.0f1` / URP `17.6.0` / Windows PC）  
> **用途**：供课程答辩 PPT、课堂讲稿与模拟答辩 Q&A 编写，所有公式、参数与代码路径均与实际工程完全一致。

---

## 一、核心技术一：立体机动抓钩与墙面跑酷的数学和物理实现

### 1.1 抓钩系统（弹簧牵引 + 摆荡切向控制）
- **代码位置**：`Assets/Scripts/AirRail.cs`（`ClosestHook`、`TryHook`、`Move`、`Release`）
- **双模式目标探测**：
  1. **锚点优先吸附**：遍历场景预设高空锚点 `CampusWorld.Hooks`，计算玩家视线方向 `Aim` 与目标方向单位向量的点积 $\cos\theta = \hat{d} \cdot \text{Aim}$，筛选距离在 $[3, 75]\,\text{m}$、视角余弦值 $\ge 0.865$（约 $30^\circ$ 锥角内）且无障碍物遮挡（`Physics.Raycast`）的最佳锚点。
  2. **自由表面附着**：若未瞄准锚点，则向准星发射最远 `58 m` 的射线检测任意高于玩家腰部（`hit.point.y > Pos.y + 1.4f`）的非敌人墙体表面，支持自由立体机动。
- **摆荡与牵引物理模型**：
  - 设锚点到玩家质心的单位牵引方向为 $\hat{p} = \frac{\vec{A} - (\vec{P} + \vec{u})}{\|\vec{A} - (\vec{P} + \vec{u})\|}$。
  - 将玩家的键盘水平输入方向 $\vec{d}_{\text{input}}$ 投影到垂直于绳索方向的切平面上，得到**摆荡切向分量**：
    $$\vec{d}_{\text{swing}} = \text{ProjectOnPlane}(\vec{d}_{\text{input}}, \hat{p}) = \vec{d}_{\text{input}} - (\vec{d}_{\text{input}} \cdot \hat{p})\hat{p}$$
  - 合成期望速度矢量并用有限加速度平滑逼近（避免瞬移与突兀抖动）：
    $$\vec{v}_{\text{target}} = \hat{p} \cdot v_{\text{pull}} + 2.2\,\vec{u} + \vec{d}_{\text{swing}} \cdot v_{\text{swing}}$$
    $$\vec{v}(t+\Delta t) = \text{MoveTowards}\big(\vec{v}(t),\ \vec{v}_{\text{target}},\ 68\,\Delta t\big)$$
  - 当距离锚点小于 `3.4 m` 时自动脱钩，保留 $72\%$ 惯性并附加 $+3.8\,\text{m/s}$ 向上越顶冲量；发生顶部或侧向墙体碰撞（`CollisionFlags.Above / Sides`）时主动脱钩并将速度沿墙面投影衰减，杜绝穿墙。

### 1.2 墙面奔跑（Wall-Run）与蹬墙跳跃（Wall-Jump）
- **代码位置**：`Assets/Scripts/AirRail.cs`（`DetectWall`、`Move`、`View`）
- **竖直墙体判定**：空中状态且按住前进时，向角色左右两侧发射 `0.82 m` 射线，仅接受近竖直表面（$|n_y| < 0.25$），避免误把斜坡或地面当墙跑。
- **沿墙切线与防无限攀升**：
  - 通过法线与世界向上向量的叉积求得沿墙水平切线：
    $$\vec{t}_{\text{wall}} = \vec{n}_{\text{wall}} \times \vec{u}$$
    若 $\vec{t}_{\text{wall}} \cdot \vec{f}_{\text{cam}} < 0$ 则取反，保证始终沿玩家视野前方奔跑。
  - 墙跑期间重力由 `21 m/s²` 降至 `3.2 m/s²`，最长持续 `2.2 s`，同时以 `lastWallCol` + `sameWallCD = 0.58 s` 限制短时间内重复吸附同一面墙，彻底避免“单墙无限往上爬”的物理漏洞。
  - 视觉反馈：相机滚转角 `camRoll` 通过阻尼插值平滑倾斜 $\pm 11.5^\circ$（远离墙面一侧倾斜），动态 FOV 拉宽至 `78°`。
- **蹬墙跳跃**：墙跑中按空格触发三维离墙冲量：
  $$\vec{v}_{\text{walljump}} = \vec{n}_{\text{wall}} \cdot 10.2 + \vec{t}_{\text{wall}} \cdot (0.65\,v_{\text{wall}}) + \vec{u} \cdot 9.1$$
  玩家可借此在两面平行掩体墙之间连续左右跳切，与抓钩和滑铲形成完整《泰坦陨落》式高速机动链。

### 1.3 滑铲（Slide）与滑铲跳
- **代码位置**：`Assets/Scripts/AirRail.cs`（`StartSlide`、`CanStandUp`、`EndSlide`）
- 冲刺接地状态按 `Ctrl/C` 进入滑铲：`CharacterController` 高度平滑从 `1.84 m` 降至 `1.02 m`（眼高 `1.67 m -> 0.92 m`），赋予 `16.8 m/s` 初始滑行加速并按 `slideFriction` 衰减；滑铲中按空格可触发**滑铲跳**，保留 `1.08×` 水平惯性；起身前执行头顶球形空间检测（`Physics.CheckSphere(Pos + 1.48u, 0.32f)`），防止低矮通道内卡头。

---

## 二、核心技术二：榴弹抛物线预测、碰撞反弹与制导导弹实现

### 2.1 榴弹共享积分器与抛物线预览
- **代码位置**：`Assets/Scripts/Combat.cs`（`ArcStep`、`Forecast`、`StepShots`、`Explosion`）
- **核心设计——预测线与真实弹体共享同一物理步进函数 `ArcStep`**：
  - 每个子步长 $\Delta t \le 0.01667\,\text{s}$ 内使用半隐式/解析位移公式：
    $$\Delta \vec{p} = \vec{v}\,\Delta t - \frac{1}{2} g\,\Delta t^2\,\vec{u},\qquad \vec{v} \leftarrow \vec{v} - g\,\Delta t\,\vec{u}$$
  - 使用 `Physics.SphereCast(p, 0.145f, ...)` 替代细射线检测球体体积碰撞，命中墙面后将位置沿法线推出 `0.165 m` 防止穿模，并按能量恢复系数 $e = 0.74$ 计算反射速度：
    $$\vec{v}' = \text{Reflect}(\vec{v}, \vec{n}) \times 0.74$$
  - 按住 `Q` 时调用 `Forecast()` 以相同 `fuse / 60` 步长向前推演 60 步并渲染 `LineRenderer`，因此在掩体拐角“打反弹球”时**预览落点与实际爆炸点完全一致**。
  - 爆炸结算（`Explosion`）先按 `6.6 m` 球形半径筛选敌人，再对每个敌人做射线遮挡检测，确保厚墙能正确挡住爆炸伤害，同时触发粒子火球与环形冲击波 `Shockwave`。

### 2.2 制导导弹（有限角速度追踪与丢目标处理）
- **代码位置**：`Assets/Scripts/Combat.cs`（`AimLock`、`Fire`、`StepShots`）
- **锁定进度判定**：机甲模式下每帧计算视野中心 `Aim` 与所有可见无人机的方向点积，当 $\text{Aim} \cdot \hat{d} > 0.955$（约 $17^\circ$ 锁定框）时累计锁定进度 `locking`（`0 -> 1` 约 `0.35 s`），锁定完成后发出提示音并高亮科技青色锁定框。
- **有限转弯能力追踪**：发射初始赋予向上抬升速度（`Aim * 36 + up * 15`）形成真实导弹跃升弧线；飞行中每子步使用 `Vector3.RotateTowards` 以**最大角速度 `4.2 rad/s`** 和最大速度增量 `42 m/s²` 转向目标方向，而不是生硬的直线瞬转。
- **丢目标优雅处理**：若飞行途中原锁定无人机已被击毁，导弹不会凭空消失，而是自动在前向视锥（点积 $> 0.25$、`90 m` 内）重新捕获最近目标；若无剩余目标，则转入受微重力影响的自由弹道飞行直至命中地表或超时自爆。

### 2.3 激光反射机制（`BeamWeapon.cs`）
- 激光主光束命中金属/偏转掩体墙（`Deflector`）时，利用 `Vector3.Reflect(Aim, h.normal)` 生成第二段科技青色反射光束，可绕过掩体直接打击隐藏在墙后的无人机，同时共享过热散热条机制。

---

## 三、开发中真实遇到的难点与解决方法

| 序号 | 真实开发难点 | 根因分析 | 实际解决方案与代码位置 |
|---|---|---|---|
| 1 | **右键抓钩与传统 FPS 右键开镜按键冲突** | 立体机动中抓钩属于高频核心动作，必须保留鼠标右键；若开镜也绑右键会导致操作互相打断 | 将精确开镜（ADS）解耦至独立键位 **`V`（切换）/ 鼠标中键（按住）**，并同步做视角灵敏度衰减（`0.62×`）、FOV 缩放（`68° -> 54°`）与枪械中心对齐插值（`AirRail.cs:Update / View`） |
| 2 | **榴弹预览抛物线与实弹反弹轨迹偏差** | 早期若用公式画线、实弹靠 Unity Rigidbody 物理反弹，因摩擦/时间步差异会导致拐角反弹落点不准 | 抽象出确定性共享步进函数 `ArcStep(ref p, ref v, dt, out hit)`，预测线与实际飞行子步（`<= 0.01667s`）完全复用同一份 `SphereCast + Reflect * 0.74` 逻辑（`Combat.cs:ArcStep`） |
| 3 | **墙跑无限单墙攀升与滑铲低矮空间卡头** | 空中反复脱离并立刻重贴同一面墙可不断重置向上初速度；低矮掩体下松开滑铲会令胶囊体穿入天花板 | 引入 `lastWallCol + sameWallCD = 0.58s` 阻止单墙连刷，并限制单次墙跑 `2.2s`；滑铲起身前增加 `CanStandUp()` 头顶球形清障检测（`AirRail.cs:DetectWall / CanStandUp`） |
| 4 | **机甲被毁直接判定失败导致挫败感过高** | 玩家辛辛苦苦登机后若被重装/Boss 集火打爆机甲直接 Game Over 体验生硬 | 在 `ExitMecha(destroyed: true)` 中实现**紧急弹射机制**：机甲损毁时触发大爆炸特效并将驾驶员向上后方弹射、保留 60 HP 继续步兵作战，既符合科幻机甲设定又提升容错（`AirRail.cs:ExitMecha`） |
| 5 | **程序化校园与 Codex 精细场景整合冲突风险** | 原工程启动时自动在 `CampusWorld` 中程序化生成全部建筑，后续合入 Codex 场景易导致双倍建筑重叠 | 在 `CampusWorld` 构造函数中增加 `CodexCampusRoot` / `Resources/Prefabs/CampusSceneOverride` 自动检测，一旦接入外部精细场景即自动跳过旧版程序化建筑生成，同时保留地面安全层与接口坐标（`CampusWorld.cs:CampusWorld`） |
| 6 | **跨电脑路径与中文/空格目录兼容问题** | 课程要求可执行文件命名为 `肖铭科 fps jk test.exe`（含中文与空格），存档路径若写死相对路径易在不同机器报错 | 离线账号采用 `Application.persistentDataPath` + PBKDF2-SHA256 盐值哈希存储，彻底脱离安装目录权限与中文路径限制（`PilotStore.cs`） |
