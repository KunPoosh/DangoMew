# DangoMew

一个使用 **Unity 6 + URP + VContainer** 构建的  
**2D 横版动作 / 类银河恶魔城 Demo**。

本项目主要用于展示：

- 游戏开发工程化能力
- Unity 架构设计（DI / Service / Game层）
- 动作游戏核心手感实现
- AI 与 Boss 战斗逻辑设计

---

# 🎮 Gameplay

核心玩法闭环：

出生点  
→ 教学区  
→ 获得 **二段跳能力**  
→ 进入 Boss 区域  
→ 击败 Mini-Boss  
→ 胜利结算  


---

# 🧠 技术亮点

## 动作手感系统

玩家移动系统包含：

- Coyote Time（宽限跳）
- Jump Buffer（跳跃预输入）
- Jump Cut（短跳 / 长跳）
- 空中控制（Air Control）

保证横版动作游戏的操作手感。

---

## 战斗系统

玩家攻击系统实现：

- 攻击前摇 / 判定帧 / 后摇
- Hitbox 检测
- 击退系统
- 无敌帧系统

通过接口解耦：


IDamageable


玩家与敌人统一伤害接口。

---

## Enemy AI

普通敌人 AI：

- Patrol 巡逻
- Player Detection
- Chase 追击
- 接触伤害
- 击退反馈

---

## Mini Boss

Boss 包含两种攻击模式：

**Melee Attack**

近战攻击

**Dash Attack**

冲刺攻击

Boss 使用简单状态机：


Idle
Chase
MeleeAttack
DashAttack
Recover
Dead


并包含：

- 攻击前摇
- 冷却时间
- 冲刺碰撞伤害

---

## Boss UI

Boss 血条通过事件系统驱动：


BossHealth
OnHpChanged
OnDead


UI 只订阅事件。

实现 **逻辑与表现层解耦**。

---

## Scene Flow System

使用 Service 管理场景：


SceneFlowService


支持：

- Start Game
- Reload Scene
- Return to Menu

---

# 🧩 项目架构

项目使用 **VContainer DI 架构**。

原则：

- 不使用 `FindObjectOfType`
- 服务通过 DI 注入
- 游戏逻辑与 UI 解耦

---

# 🧱 技术栈

Engine


Unity 6 LTS


Rendering


URP 2D
Light2D


Camera


Cinemachine


Architecture


VContainer (Dependency Injection)


Input


Unity Input System


---

# 💾 当前功能

✔ 玩家移动  
✔ 跳跃 / 二段跳  
✔ 玩家攻击  
✔ 普通敌人 AI  
✔ Boss 战斗  
✔ Boss 血条  
✔ 游戏流程闭环  

---

# 🚧 计划扩展

未来可能增加：

- Inventory 系统
- Save / Load 系统
- 更多 Boss
- 技能系统
- 动画系统
- 音效系统

---

# 📦 构建方式

Unity Version


Unity 6 LTS


打开项目后：


Scenes/Boot


运行游戏。

---

# 👤 作者

波波沙

Software Engineering Student  
Unity / Gameplay Programming