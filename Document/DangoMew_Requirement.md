# DangoMew Demo 需求文档

> **最后更新：** 2026-03-23
> **文档版本：** v2.0

---

## 1. 项目概述

**项目名：** DangoMew\
**类型：** 2D 横版动作 / 类银河恶魔城

**目标：**\
在小体量内容下实现完整闭环，并展示以下能力：

- 工程化能力（DI、存档、系统拆分）
- 表现能力（骨骼动画、镜头、灯光、音频）
- 战斗设计能力（模组化攻击、硬直/韧性系统、连段）
- 物品与背包系统（装备、消耗品、世界掉落）

**目标平台：**\
PC（Windows x64）

---

## 2. 技术栈与工程约束

| 类别 | 技术选型 |
|------|---------|
| 引擎 | Unity 6.0 LTS |
| 渲染 | URP 2D + Light2D |
| 动画 | Unity 2D Animation（骨骼动画）+ Animator |
| 镜头 | Cinemachine 3.x（2D） |
| 输入 | Input System 1.18 |
| 架构 | VContainer 1.17（Dependency Injection） |
| 数据存储 | JSON 文件存储 |
| 资源来源 | AI 生成图像 + PS 后处理 / 音效 BGM 自制或开源标注 |

### DI 原则

- 禁止业务层直接使用 `FindObjectOfType`（Boss 的 `FindGameObjectWithTag` 待后续重构）
- 所有服务通过 **DI 注入**
- 场景入口 `LifetimeScope` 负责注册

---

## 3. 当前完成度总览

### 3.1 已完成功能

#### 玩家移动（PlayerController）
- [x] 左右移动（地面/空中不同加速度）
- [x] 跳跃
- [x] Coyote Time（宽限跳）
- [x] Jump Buffer（跳跃预输入）
- [x] Jump Cut（短按短跳 / 长按高跳）
- [x] 二段跳（需通过 DoubleJumpPickup 解锁）
- [x] 朝向翻转（VisualRoot 缩放）
- [x] 受击移动锁定 / 朝向锁定 / 跳跃锁定

#### 玩家攻击（PlayerAttack）
- [x] 数据驱动的地面连段（AttackStepData[] 配置）
- [x] 数据驱动的空中连段（AirAttackStepData[] 配置）
- [x] 攻击缓冲输入
- [x] 连段窗口（comboWindowOpen/Close）
- [x] OverlapBox 命中判定
- [x] 伤害 = 基础属性 × 招式百分比（Attack / PoiseDamage / Impact）
- [x] 空中攻击时锁定速度和重力
- [x] 攻击 Debug 可视化（Gizmos + Sprite 闪烁）

#### 玩家生命（PlayerHealth）
- [x] HP / 坚韧值同步 PlayerStateService
- [x] 受击扣血、无敌帧、闪烁
- [x] 击退（ApplyKnockback）
- [x] 死亡重生到出生点

#### 玩家动画（PlayerAnimator + Jummi 骨骼）
- [x] 骨骼动画角色 Jummi-v1.2（PSD 分层 + SpriteSkin + IK）
- [x] Animator 状态机：idle / run / jump_start / jump / fall / land
- [x] 附加层：Ears / Hair / Skirt（独立权重）

#### 敌人系统（当前 1 种：DummyEnemy）
- [x] 巡逻 / 追击 AI（EnemyController）
- [x] 受击反馈：硬直 / 重硬直 / 韧性击破（EnemyStaggerReceiver）
- [x] 击退（EnemyKnockback：light / heavy / poise-break）
- [x] 命中闪白（EnemyHitFlash）
- [x] 接触伤害（EnemyContactDamage）
- [x] 世界空间 HP/韧性条 UI（EnemyStatusUIController）
- [x] 死亡销毁

#### Boss 系统（当前 1 个：MiniBoss）
- [x] 状态机：Idle / Chase / MeleeAttack / DashAttack / Recover / Stagger / HeavyStagger / PoiseBreak / Dead
- [x] 近战攻击（前摇 → 判定 → 后摇，动作韧性加成）
- [x] 冲刺攻击（前摇 → 冲刺 → 接触伤害 → 后摇，冷却时间）
- [x] 受击反馈系统（与敌人同构）
- [x] Boss 血条 / 韧性条 UI（BossUIController）
- [x] 击败 → 胜利结算面板（VictoryUIController）

#### 背包系统（InventoryService + UI）
- [x] 64 格背包
- [x] 武器栏 ×2 / 护甲栏 ×3 / 饰品栏 ×10（5 格默认解锁）
- [x] 快捷使用栏 ×1
- [x] 物品类型：武器(WeaponDefinition) / 护甲(ArmorDefinition) / 饰品(AccessoryDefinition) / 消耗品(ConsumableDefinition)
- [x] ScriptableObject 物品数据（ID / 名称 / 描述 / 图标 / 类型 / 稀有度 / 堆叠 / 世界掉落缩放）
- [x] 拖拽式物品交互（Take / Put 模型）
- [x] 堆叠 / 合并 / 排序
- [x] 装备 / 卸装（含属性重算）
- [x] 消耗品使用（即时回血 / 限时 BUFF）
- [x] Tooltip 提示（属性、效果详情）
- [x] 丢弃物品 → 世界掉落生成（WorldItemSpawner）
- [x] 世界物品（WorldItem）：稀有度发光、磁吸拾取、生成保护时间
- [x] 背包打开时暂停游戏时间

#### 玩家属性系统（PlayerStateService）
- [x] 跨场景状态管理
- [x] 固有属性 + 装备加成 + BUFF 加成 = 有效属性
- [x] 属性类型：Attack / PoiseDamage / Impact / Defense / MaxHp / MoveSpeed
- [x] BUFF 系统（限时、可叠加）

#### 场景流程（SceneFlowService）
- [x] Boot → MainMenu → Game 完整流程
- [x] 异步场景加载
- [x] 重载当前场景

#### 架构
- [x] VContainer DI 全局/场景 LifetimeScope
- [x] BootLifetimeScope（全局单例：PlayerStateService / InventoryService / SceneFlowService）
- [x] GameLifetimeScope（场景级注册：Player / Boss UI / Inventory UI / WorldItemSpawner 等）
- [x] MainMenuLifetimeScope

#### 地图与场景（当前 Game 场景）
- [x] 基础关卡地形（Level 对象、地面碰撞体）
- [x] 巡逻点（PatrolPoint）
- [x] 二段跳拾取点（DoubleJumpPickup）
- [x] URP 2D Global Light
- [x] Cinemachine 跟踪相机

#### UI 系统
- [x] 主菜单（开始按钮）
- [x] Boss 血条 / 韧性条
- [x] 胜利结算面板（重开 / 回主菜单）
- [x] 背包 UI（含装备区、Tooltip）
- [x] 敌人头顶血条 / 韧性条

#### 编辑器工具
- [x] Prefab 结构导出（ExportPrefabHierarchy）
- [x] Animator 结构导出（ExportAnimatorController）
- [x] 场景结构导出（ExportSceneHierarchy）

---

### 3.2 待完成功能

以下是项目剩余的开发目标，按优先级排列：

---

## 4. 核心目标需求

### 4.1 玩家攻击优化（模组化）

**现状：** 攻击系统已实现数据驱动连段（AttackStepData），但缺少攻击动画、攻击特效，且攻击手感需要进一步打磨。

**目标：**
- [ ] 攻击动画融入 Animator 状态机（Attack_1 / Attack_2 / Attack_3 + AirAttack）
- [ ] 攻击时的视觉反馈（挥砍特效、命中特效、屏幕震动）
- [ ] 攻击手感调优（前摇/后摇时间、击退感、顿帧/HitStop）
- [ ] 武器类型对攻击模组的影响（不同武器 → 不同连段数据，后续扩展）

### 4.2 敌人扩充（目标：5 种普通敌人 + 1 Boss）

**现状：** 1 种普通敌人（DummyEnemy：巡逻/追击）+ 1 个 Boss（MiniBoss：近战+冲刺）。

**目标：5 种普通敌人**

| # | 敌人名（暂定） | 行为特征 | 备注 |
|---|--------------|---------|------|
| 1 | DummyEnemy（已有） | 巡逻 / 追击 / 接触伤害 | 基础近战型，需替换美术 |
| 2 | RangedEnemy | 远程投射物攻击 / 保持距离 | 需要新增投射物系统 |
| 3 | FlyingEnemy | 空中飞行 / 俯冲攻击 | 不受地面约束 |
| 4 | ShieldEnemy | 正面格挡 / 需要绕背攻击 | 防御机制型 |
| 5 | FastEnemy | 高速冲刺 / 闪避 | 敏捷型 |

**BOSS 改进（MiniBoss）：**
- [ ] 增加至 3~4 种攻击模式（目前：近战 + 冲刺，可增加：跳砸 / 召唤小怪 / 蓄力范围攻击）
- [ ] Boss 阶段转换（如 HP < 50% 进入狂暴模式，攻速加快/新招式）
- [ ] Boss 战前演出/对话
- [ ] Boss 击败特效和演出

### 4.3 地图设计与扩充

**现状：** Game 场景有基础地形和碰撞体，缺少完整关卡设计。

**目标：**
- [ ] Tilemap 搭建完整关卡地图（建议 3~5 个区域）
- [ ] 区域划分：
  - 出生点 / 教学区
  - 探索区（含普通敌人、拾取物）
  - 能力获取区（二段跳）
  - 高台阻挡（需二段跳通过）
  - Boss 区域（门 / 触发进入）
- [ ] 一定规模的地图（横向 + 纵向探索空间）
- [ ] 画面风格统一（Tilemap 贴图、背景层、前景装饰一致的美术风格）
- [ ] 视差滚动背景（Parallax）
- [ ] 地图中散布可交互元素（宝箱、NPC、检查点等）

### 4.4 UI 系统完善

**现状：** 主菜单仅一个开始按钮；Game HUD 仅 Boss 血条和背包面板。

**目标：**

#### HUD
- [ ] 玩家 HP 条（始终显示）
- [ ] 玩家技能/能力指示器
- [ ] 快捷使用栏 UI 显示（始终显示在 HUD）

#### 菜单系统
- [ ] 暂停菜单（继续 / 重开 / 设置 / 退出）
- [ ] 设置菜单（音量、语言等）
- [ ] 失败结算界面（死亡 → 重生 / 回主菜单）

#### 主菜单增强
- [ ] 主菜单美化（标题、背景、按钮样式）
- [ ] 继续游戏 / 新游戏 / 设置 / 退出

### 4.5 存档系统（Save / Load）

**现状：** 尚未实现。架构已具备条件（PlayerStateService / InventoryService 有 Reset 方法），需要新建 SaveService。

**存储格式：** JSON

**存档内容：**
- 玩家位置（或检查点 ID）
- 当前 HP / 坚韧值
- 已解锁能力列表（二段跳等）
- 背包物品列表（itemId + 数量）
- 装备栏状态（武器/护甲/饰品 各槽位 itemId）
- 快捷栏状态
- Boss 击败状态
- 游戏进度标记

**存档触发：**
- 检查点交互时自动保存
- 获得能力时自动保存
- 击败 Boss 时自动保存

**版本兼容：**
- SaveData 增加 `version` 字段
- 缺失字段时使用默认值

### 4.6 美术资源替换

**现状：** 玩家有完整骨骼角色（Jummi），但敌人和 Boss 使用占位方块贴图；武器图标已有 5 张；场景地图使用测试贴图。

**目标：**
- [ ] 敌人角色美术（5 种敌人各自的 Sprite/动画）
- [ ] Boss 美术资源
- [ ] Tilemap 瓦片素材（地面、墙壁、平台、装饰等，风格统一）
- [ ] 背景素材（多层视差背景）
- [ ] UI 素材（血条、按钮、面板、图标等统一风格）
- [ ] 物品图标（消耗品、护甲、饰品等）
- [ ] 特效素材（攻击、受击、死亡、拾取等）

### 4.7 动画调优

**现状：** Jummi 骨骼动画完成 idle / run / jump / fall / land，缺少攻击和受伤动画。

**目标：**
- [ ] 补充攻击动画（地面连段各段 + 空中攻击）
- [ ] 补充受伤动画（Hurt）
- [ ] 补充死亡动画（Die）
- [ ] 现有动画过渡参数调优（混合时间、退出时间等）
- [ ] 敌人/Boss 动画（至少基础状态：idle / move / attack / hit / die）

---

## 5. 核心玩法闭环

游戏流程：

```
主菜单（新游戏/继续）
→ 出生点
→ 教学区（学会基本操作、遭遇第一种敌人）
→ 探索区（多种敌人、物品掉落、收集装备）
→ 获取二段跳能力
→ 通过高台阻挡
→ 深入区域（更强的敌人、更好的装备）
→ Boss 区域入口
→ 击败 Boss
→ 胜利结算（可重开 / 回主菜单）
```

### 关键能力

**二段跳（Double Jump）** — 已实现

### 阻挡设计

**高台阻挡** — 获得二段跳前无法通过

---

## 6. 架构与模块划分

```
Assets/Scripts/
├── Core/           # 接口、工具类
│   └── IDamageable.cs
├── Data/           # ScriptableObject 数据定义
│   ├── Items/      # 物品定义（Weapon/Armor/Accessory/Consumable）
│   └── StatModifier.cs
├── Game/           # 游戏运行时逻辑
│   ├── Player/     # 玩家控制、攻击、生命、动画、拾取
│   ├── Enemy/      # 敌人 AI、生命、击退、硬直
│   ├── Boss/       # Boss 控制、生命、击退、硬直
│   ├── Pickup/     # 能力拾取物
│   └── World/      # 世界物品（掉落物、生成器）
├── Infrastructure/ # DI 容器、场景入口
│   ├── BootLifetimeScope.cs
│   ├── GameLifetimeScope.cs
│   ├── MainMenuLifetimeScope.cs
│   └── BootEntryPoint.cs
├── Services/       # 跨场景服务
│   ├── PlayerStateService.cs
│   ├── InventoryService.cs
│   └── SceneFlowService.cs
└── UI/             # UI 控制器
    ├── MainMenu/
    └── Game/
        ├── Enemy/
        ├── Inventory/
        └── Scenes/
```

### 需要新增的模块（预估）

| 模块 | 位置 | 说明 |
|------|------|------|
| SaveService | Services/ | JSON 存档读写 |
| SaveData | Data/ | 存档数据结构 |
| AudioService | Services/ | 音频管理（BGM/SFX） |
| CheckpointSystem | Game/ | 检查点交互与存档触发 |
| ProjectileSystem | Game/Projectile/ | 远程敌人投射物 |
| HUD UI | UI/Game/HUD/ | 玩家血条、快捷栏等常驻 UI |
| PauseMenu | UI/Game/Scenes/ | 暂停菜单 |
| SettingsUI | UI/ | 设置面板 |

---

## 7. 非功能性要求

### 性能

使用 **对象池** 至少应用于：
- 敌人投射物
- 击中特效粒子
- 伤害数字（如果实现）

### 可维护性

- 关键系统需要代码注释（已有的系统注释规范较好）
- 脚本命名规范统一（PascalCase 类名，已遵循）

### 版本管理

Git Commit 规范：`feat` / `fix` / `refactor` / `docs`

---

## 8. 验收标准（Definition of Done）

### 流程完整性
- [ ] 能从主菜单选择新游戏进入
- [ ] 可以完整跑通游戏流程（教学 → 探索 → 能力 → Boss → 结算）
- [ ] 可以看到胜利 / 失败结算
- [ ] 存档读取后可恢复关键状态

### 战斗
- [ ] 攻击有清晰的动画和反馈
- [ ] 5 种敌人各有区分度
- [ ] Boss 有多阶段 / 多招式，有挑战性

### 背包（已基本完成）
- [x] 可以打开 / 关闭
- [x] 可以拾取物品
- [x] 可以显示 / 堆叠 / 排序
- [x] 可以装备 / 卸装
- [x] 可以使用消耗品
- [x] Tooltip 显示

### 地图
- [ ] 有清晰的区域划分
- [ ] 画面风格统一
- [ ] 有探索感和回路设计

### 动画
- [ ] 动画过渡自然
- [ ] 攻击动画与判定时间匹配
- [ ] 不出现明显穿模 / 错位

### UI
- [ ] HUD 信息清晰
- [ ] 菜单交互流畅
- [ ] 视觉风格与游戏匹配

### README
项目 README 必须包含：
- 演示视频 / GIF
- 操作说明
- 技术亮点
- 架构说明
- 构建方式

---

## 9. 开发优先级路线图

| 阶段 | 内容 | 依赖 |
|------|------|------|
| **P0** | 玩家攻击动画 + 手感优化 | 美术资源（攻击动画帧） |
| **P0** | 玩家 HUD（HP 条 + 快捷栏） | — |
| **P1** | 敌人扩充（2~5号敌人） | 美术资源 + 可能需投射物系统 |
| **P1** | Boss 招式扩充 + 阶段化 | — |
| **P1** | Tilemap 地图搭建 + 区域设计 | 瓦片美术资源 |
| **P2** | 存档系统 (SaveService) | — |
| **P2** | 暂停菜单 / 设置菜单 | — |
| **P2** | 主菜单增强（继续/新游戏） | 存档系统 |
| **P3** | 美术资源全面替换 | 所有美术资产就绪 |
| **P3** | 动画调优（全角色） | 美术资源 |
| **P3** | 音频系统（BGM / SFX） | 音频资源 |
| **P3** | 视差背景 / 场景装饰 | 美术资源 |
| **P4** | 最终调试与打磨 | 以上全部 |
| **P4** | README + 演示录制 | 以上全部 |
