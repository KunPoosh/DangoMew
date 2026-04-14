# DangoMew Demo 需求文档

> **最后更新：** 2026-04-14
> **文档版本：** v3.0
> **游戏版本：** v0.1.0（已发布）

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

- 禁止业务层直接使用 `FindObjectOfType`
- 所有服务通过 **DI 注入**
- 场景入口 `LifetimeScope` 负责注册

---

## 3. 功能完成度总览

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
- [x] 伤害 = 基础属性 x 招式百分比（Attack / PoiseDamage / Impact）
- [x] 空中攻击时锁定速度和重力
- [x] 攻击 Debug 可视化（Gizmos + Sprite 闪烁）
- [x] 攻击视觉反馈（挥砍特效 HitVFX、屏幕震动 ScreenShake、顿帧 HitStop）

#### 玩家生命（PlayerHealth）
- [x] HP / 坚韧值同步 PlayerStateService
- [x] 受击扣血、无敌帧、闪烁
- [x] 击退（ApplyKnockback）
- [x] 生命恢复机制
- [x] 死亡流程状态机（DeathSequenceService + DeathSequenceRunner）
- [x] 死亡重生到检查点（场景重载回档）
- [x] 死亡音效与 BGM 切断
- [x] 死亡摄像头效果（DeathCameraEffect）

#### 玩家动画（PlayerAnimator + Jummi 骨骼）
- [x] 骨骼动画角色 Jummi（PSD 分层 + SpriteSkin + IK）
- [x] Animator 状态机：idle / run / jump_start / jump / fall / land
- [x] 附加层：Ears / Hair / Skirt（独立权重）
- [x] 脚步声事件中继（FootstepEventRelay）

#### 玩家音频（PlayerAudioController）
- [x] 攻击、受击、死亡音效
- [x] 脚步声

#### 敌人系统（史莱姆 + 变体）
- [x] 巡逻 / 追击 AI（EnemyController）
- [x] 史莱姆敌人（SlimeController + SlimeVariant 多变体支持）
- [x] 受击反馈：硬直 / 重硬直 / 韧性击破（EnemyStaggerReceiver）
- [x] 击退（EnemyKnockback：light / heavy / poise-break）
- [x] 命中闪白（EnemyHitFlash）
- [x] 接触伤害（EnemyContactDamage）
- [x] 世界空间 HP/韧性条 UI（EnemyStatusUIController）
- [x] 死亡碎片效果（DeathDebrisSpawner + DeathDebrisService）
- [x] 战利品掉落（EnemyLootDrop）
- [x] 敌人刷怪机制（EnemySpawner + SpawnPoint + SpawnedEnemy）
- [x] 敌人音频（SlimeAudioController）
- [x] 安全区域反应接口（ISafeZoneReactive）

#### Boss 系统（史莱姆王 SlimeKing）
- [x] 状态机：Idle / Chase / MeleeAttack / DashAttack / Recover / Stagger / HeavyStagger / PoiseBreak / Dead
- [x] 近战攻击（前摇 -> 判定 -> 后摇，动作韧性加成）
- [x] 冲刺攻击（前摇 -> 冲刺 -> 接触伤害 -> 后摇，冷却时间）
- [x] 射弹攻击（Projectile 投射物系统）
- [x] 受击反馈系统（与敌人同构）
- [x] Boss 血条 / 韧性条 UI（BossUIController）
- [x] Boss 战摄像头放大（BossCameraZoom）
- [x] Boss 生成点与生命周期管理（BossSpawnPoint + IBossInitializable）
- [x] Boss 动画事件中继（SlimeKingAnimEventRelay）
- [x] Boss 音频控制（SlimeKingAudioController）
- [x] Boss 进度追踪（BossProgressService）
- [x] 击败 -> 胜利结算

#### 背包系统（InventoryService + UI）
- [x] 64 格背包
- [x] 武器栏 x2 / 护甲栏 x3 / 饰品栏 x10（5 格默认解锁）
- [x] 快捷使用栏 x1
- [x] 物品类型：武器 / 护甲 / 盾牌(ShieldDefinition) / 饰品 / 消耗品
- [x] ScriptableObject 物品数据（ID / 名称 / 描述 / 图标 / 类型 / 稀有度 / 堆叠 / 世界掉落缩放）
- [x] 拖拽式物品交互（Take / Put 模型）
- [x] 堆叠 / 合并 / 排序
- [x] 装备 / 卸装（含属性重算）
- [x] 消耗品使用（即时回血 / 限时 BUFF）
- [x] Tooltip 提示（属性、效果详情）
- [x] 丢弃物品 -> 世界掉落生成（WorldItemSpawner）
- [x] 世界物品（WorldItem）：稀有度发光（RarityGlowHelper）、磁吸拾取、生成保护时间
- [x] 背包打开时暂停游戏时间
- [x] 背包交互音效

#### 玩家属性系统（PlayerStateService）
- [x] 跨场景状态管理
- [x] 固有属性 + 装备加成 + BUFF 加成 = 有效属性
- [x] 属性类型：Attack / PoiseDamage / Impact / Defense / MaxHp / MoveSpeed
- [x] BUFF 系统（限时、可叠加）

#### 存档系统（SaveService + SaveData）
- [x] JSON 文件存储
- [x] 存档内容：玩家位置（检查点 ID）、HP、已解锁能力、背包物品、装备栏、快捷栏、Boss 击败状态、宝箱开启状态、游戏进度标记
- [x] 检查点交互时自动保存
- [x] 主菜单存档槽选择（SaveSlotEntryUI）
- [x] 版本兼容（缺失字段使用默认值）

#### 音频系统（AudioService + 音频数据）
- [x] 多通道音频管理（AudioChannel）
- [x] BGM 库（MusicLibrary）
- [x] 音效库（SFXLibrary）
- [x] 语音库（CVLibrary）
- [x] 房间环境音（RoomEnvironment + RoomAmbience + RoomRandomSFX + RoomSFXPoint）
- [x] 游戏音频控制器（GameAudioController + AudioManagerBehaviour）
- [x] 主菜单音频（MainMenuAudioController）
- [x] UI 按钮音效（UIButtonSFX）

#### 场景流程（SceneFlowService）
- [x] Boot -> MainMenu -> Game 完整流程
- [x] 异步场景加载
- [x] 重载当前场景（死亡重生）

#### 房间系统（RoomService + RoomController）
- [x] 房间控制器（RoomController）
- [x] 房间管理器（RoomManager）
- [x] 房间门（RoomDoor）
- [x] 摄像头裁剪（RoomClipTarget）

#### 地图与世界交互
- [x] 基础关卡地形（Tilemap 地图搭建）
- [x] 视差滚动背景（ParallaxLayer）
- [x] 检查点系统（Checkpoint）
- [x] 宝箱系统（Chest + ChestProgressService）
- [x] 告示牌系统（SignBoard）
- [x] 安全区域（SafeZone）
- [x] 单向平台（OneWayPlatform）
- [x] 新游戏初始物品（NewGameItemsGiver）
- [x] URP 2D Global Light
- [x] Cinemachine 跟踪相机（CameraFocus + CameraProxy）
- [x] 地面材质系统（GroundMaterial）

#### 视觉效果
- [x] 命中特效（HitVFX + HitVFXService）
- [x] 伤害数字（DamageNumber + DamageNumberService）
- [x] 死亡碎片（DeathDebris + DeathDebrisService）
- [x] 屏幕震动（ScreenShakeManager）
- [x] 顿帧/HitStop（HitStopManager）
- [x] Sprite 组着色（SpriteGroupTint）
- [x] 自定义光标（CursorManager）

#### UI 系统
- [x] 主菜单（开始 / 设置 / 退出 / 存档槽选择）
- [x] 主菜单动画（MainMenuAnimator）
- [x] 设置面板（SettingsPanelUI：音量 Master/BGM/SFX/Voice）
- [x] 玩家 HUD（PlayerHUDController：HP 条、头像、快捷栏指示）
- [x] Boss 血条 / 韧性条 / 名称（BossUIController）
- [x] 敌人头顶血条 / 韧性条（EnemyStatusUIController）
- [x] 背包 UI（InventoryPanelUI + 装备区 + Tooltip）
- [x] 死亡画面（DeathScreenUI）
- [x] 游戏 UI 引导（GameUIBootstrap）

#### 进度追踪
- [x] 总进度服务（ProgressService）
- [x] Boss 进度（BossProgressService）
- [x] 宝箱进度（ChestProgressService）

#### 事件系统
- [x] 命中事件总线（HitEventBus + HitContext + HealContext）
- [x] 玩家受伤事件总线（PlayerDamageEventBus）

#### 架构
- [x] VContainer DI 全局/场景 LifetimeScope
- [x] BootLifetimeScope（全局单例）
- [x] GameLifetimeScope（场景级注册）
- [x] MainMenuLifetimeScope
- [x] BootEntryPoint（启动入口）

#### 编辑器工具
- [x] Prefab 结构导出（ExportPrefabHierarchy）
- [x] Animator 结构导出（ExportAnimatorController）
- [x] 场景结构导出（ExportSceneHierarchy）

---

### 3.2 待完成功能

#### 多语言 / 本地化（Localization）

**现状：** 游戏内所有文本（UI、物品名称/描述、告示牌、Boss 名称等）均为硬编码中文字符串，暂无多语言支持。

**目标：**
- [ ] 引入 Unity Localization 包或自建轻量本地化方案
- [ ] 提取所有用户可见文本至本地化表
- [ ] 支持中文 / 英文切换
- [ ] 设置菜单中增加语言选项

---

### 3.3 已知问题

- [ ] 快捷栏替换物品后信息栏不会更新
- [ ] 背包格子中物品 icon 需要单独设置层级
- [ ] 背包物品 icon 需要配置描边光效

---

## 4. 核心玩法闭环

游戏流程（已完整实现）：

```
主菜单（新游戏 / 继续 / 设置）
→ 出生点
→ 教学区（学会基本操作、遭遇史莱姆敌人）
→ 探索区（多种史莱姆变体、物品掉落、收集装备）
→ 获取二段跳能力
→ 通过高台阻挡
→ 深入区域（更强的敌人、宝箱、检查点）
→ Boss 区域入口（房间门触发）
→ 击败史莱姆王 Boss（摄像头放大演出）
→ 胜利结算（可重开 / 回主菜单）
```

### 关键能力

**二段跳（Double Jump）** — 已实现

### 阻挡设计

**高台阻挡** — 获得二段跳前无法通过

---

## 5. 架构与模块划分

```
Assets/Scripts/
├── Core/               # 接口、事件总线、数据结构
│   ├── IDamageable.cs
│   ├── IStaggerable.cs
│   ├── ISpawnable.cs
│   ├── IBossInitializable.cs
│   ├── HitContext.cs / HealContext.cs
│   ├── HitEventBus.cs
│   └── PlayerDamageEventBus.cs
├── Data/               # ScriptableObject 数据定义
│   ├── Items/          # 物品定义（Weapon/Armor/Shield/Accessory/Consumable）
│   ├── Audio/          # 音频数据（AudioChannel/MusicLibrary/SFXLibrary/CVLibrary/RoomEnvironment）
│   ├── SaveData.cs
│   ├── ItemDatabase.cs
│   ├── PlayerAbility.cs
│   └── StatModifier.cs
├── Game/               # 游戏运行时逻辑
│   ├── Player/         # 玩家控制、攻击、生命、动画、音频、拾取
│   ├── Enemy/          # 敌人 AI、生命、击退、硬直、刷怪、掉落
│   ├── Boss/           # Boss 控制器、史莱姆王、音频、动画事件
│   ├── Projectile/     # 投射物系统
│   ├── Items/          # 世界物品（掉落物、生成器）
│   └── World/          # 房间、摄像头、检查点、宝箱、告示牌、安全区、
│                       # 视差、VFX（命中/伤害数字/死亡碎片）、
│                       # 屏幕震动、HitStop、音频管理、地面材质等
├── Infrastructure/     # DI 容器、场景入口
│   ├── BootLifetimeScope.cs
│   ├── BootEntryPoint.cs
│   ├── GameLifetimeScope.cs
│   └── MainMenuLifetimeScope.cs
├── Services/           # 跨场景服务
│   ├── PlayerStateService.cs
│   ├── InventoryService.cs
│   ├── SaveService.cs
│   ├── AudioService.cs
│   ├── SceneFlowService.cs
│   ├── RoomService.cs
│   ├── DeathSequenceService.cs / DeathSequenceRunner.cs
│   ├── ProgressService.cs
│   ├── BossProgressService.cs
│   └── ChestProgressService.cs
├── UI/                 # UI 控制器
│   ├── MainMenu/       # 主菜单 UI、动画、音频、存档槽
│   ├── Game/
│   │   ├── HUD/        # 玩家 HUD
│   │   ├── Enemy/      # 敌人状态 UI
│   │   ├── Inventory/  # 背包面板、装备槽、Tooltip、稀有度光效
│   │   ├── Scenes/     # Boss UI、GameUIBootstrap
│   │   └── DeathScreenUI.cs
│   ├── SettingsPanelUI.cs
│   └── UIButtonSFX.cs
└── Debug/              # 调试工具
    ├── DebugAutoHeal.cs
    └── DebugStartingItemsGiver.cs
```

---

## 6. 非功能性要求

### 性能

- 敌人刷怪机制（EnemySpawner）管理敌人生成与回收
- VFX 服务统一管理特效生命周期（HitVFXService / DamageNumberService / DeathDebrisService）

### 可维护性

- 关键系统代码注释规范
- 脚本命名规范统一（PascalCase 类名）
- 事件驱动解耦（逻辑层与表现层分离）

### 版本管理

Git Commit 规范：`feat` / `fix` / `refactor` / `docs`

---

## 7. 验收标准（Definition of Done）

### 流程完整性
- [x] 能从主菜单选择新游戏 / 继续游戏进入
- [x] 可以完整跑通游戏流程（教学 -> 探索 -> 能力 -> Boss -> 结算）
- [x] 可以看到胜利 / 死亡结算
- [x] 存档读取后可恢复关键状态

### 战斗
- [x] 攻击有清晰的动画和反馈（特效 + 屏幕震动 + 顿帧 + 伤害数字）
- [x] 敌人有区分度（史莱姆多变体）
- [x] Boss 有多招式（近战 / 冲刺 / 射弹），有挑战性

### 背包
- [x] 可以打开 / 关闭
- [x] 可以拾取物品
- [x] 可以显示 / 堆叠 / 排序
- [x] 可以装备 / 卸装
- [x] 可以使用消耗品
- [x] Tooltip 显示

### 地图
- [x] 有清晰的区域划分（房间系统）
- [x] 有视差滚动背景
- [x] 有探索感（检查点、宝箱、告示牌散布）

### UI
- [x] HUD 信息清晰（HP 条、快捷栏）
- [x] 菜单交互流畅（主菜单 + 设置 + 存档槽）
- [x] Boss 和敌人状态清晰可见

### 存档
- [x] 检查点自动保存
- [x] 主菜单可选择存档继续

### 音频
- [x] BGM / 环境音 / 音效 / 语音多通道管理
- [x] 设置面板可调节各通道音量

### 待验收
- [ ] 多语言支持

### README
项目 README 必须包含：
- [x] 操作说明
- [x] 技术亮点
- [x] 架构说明
- [x] 构建方式
- [ ] 演示视频 / GIF

---

## 8. 版本记录

| 版本 | 日期 | 说明 |
|------|------|------|
| v0.1.0 | 2026-04 | 首个完整版本，游戏流程闭环，核心系统全部实现 |
