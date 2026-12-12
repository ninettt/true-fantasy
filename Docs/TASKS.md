# TASKS · 当前里程碑

> 只写当前这一个里程碑。M1 之后再写，别提前规划。
> 任务粒度：**半天到两天**。超过一周的必须切开。
> 每条都带「完成定义」——可观察的结果，不是「做完战斗系统」这种。

---

# M0 · 技术验证 ✅ 已验收（2026-12-08）

**验收**：能玩 3 分钟不关。

**结果**：Windows 包已打出（`C:\GameDev\Build\`），实机自测六步全过——启动、标题页、进游戏、移动射击、Tab 唤出构筑板、构筑生效。

**（历史）** 12-04 的手感切片验证的是「弧光自动近战」，不是 GDD 要的「手瞄连射」；已由 Q10 拍板修正，弧光降级为后续天赋。

**2026-12-08 更新**：Q10 已拍板走手瞄，阻塞清除。切片已归档进 `Assets/AI/_Lab/`，不占主线。

- ✅ 已验证：移动、敌人追击、波次、奖励选择、起始房、程序化美术、HUD、音效
- ❌ 没验证：**输入反馈、战斗好不好玩**——这恰恰是 M0 唯一该问的问题

---

## 阻塞

> 这一项没定，下面的活可能白干。

- [x] **Q10 · 弧光自动近战怎么处理** —— 2026-12-08 拍板：**走手瞄连射**
  - 结论已写进 GDD 的 G-16 与附录变更日志（v0.6.1）
  - 弧光不删，降级为「近距离主动技能」的后续候选
  - [[DECISIONS]] Q10 已标为**已验证**

**阻塞清除。** M0 现在可以正式开工。

---

## 本周（3 项，按依赖顺序）

### T1 · 盘点两条代码线的资产 ✅ 已完成（2026-12-08）

**预计**：半天
**依赖**：无

**结果**：见下面「资产盘点」表。实际执行比计划激进——**经确认后直接删除了 19 个文件**，而不是只做判定：

- 删除（两版弃用的构筑板 + 11-15 的升级系统）：`TFBuildBoard` / `TFBuildBoardUI` / `TFBlockCard` / `TFPlacedDrag` / `AIDash` / `AIRoundUpgrade` / `AIUpgradePanelUI` / `AIUpgrades` 及其 Builder、`BuildTest.unity` / `BuildCanvas.unity` / `SampleScene_AI.unity` / `BlockView.prefab`
- 归档至 `Assets/AI/_Lab/`：`TFCoreTest` / `TFGame` / `TFPlayer` / `TFEnemy` / `TFEnemyBullet` / `TFHud` / `TFArt` / `TFSound` + 2 个 Builder + `CoreTest.unity` / `Slice.unity`
- `Assets/AI/Scripts/` 现只剩 `TFShapeDemo.cs`，`Assets/AI/Scenes/` 只剩 `ShapeDemo.unity`

---

### T2 · 手瞄连射跑通，录一段 3 分钟 ✅ 已完成（2026-12-08）

**预计**：1–2 天
**依赖**：无（**在正式线上做，别在切片上改**）

正式线 `Assets/_Project/` 里已经有 `Player` / `Weapon` / `Bullet` / `Eye`，先把它跑起来，看差在哪。

**完成定义**
- 鼠标 / 右摇杆瞄准 → 按住连射 → 打中敌人有反馈（闪白、击退、伤害数字）
- 能连续玩满 3 分钟不卡、不报错
- 留一段录屏或截图作证据

**边界**
- 不做构筑、不做 Boss、不调平衡
- 手感参数直接改 `Inspector` 就试，别先重构代码

---

### T3 · 弧光的去处 ✅ 已完成（2026-12-08）

**预计**：半天
**依赖**：Q10 ✅

**结果**：按「走手瞄」执行。
- 扇形判定那套（`TFPlayer.TryHit`、`bladeRadius` / `bladeArcDeg`）随切片一起归档进 `Assets/AI/_Lab/`，没删
- 已登记为「后续技能池」候选：近距离主动技能，见 [[DECISIONS]] Q10 结论
- GDD 的 G-16 已改为已定，附录记为 v0.6.1

**边界**：没实现技能槽系统（按计划不做）

---

## 资产盘点（T1 的产出）

> 下面是我的**初步判断**，还没核对代码。T1 就是去核对它。

| 文件 | 初判 | 理由 |
|---|---|---|
| `Assets/AI/Scripts/TFArt.cs` | 复用 | 纯代码画圆/线，程序化占位美术，跟玩法无关 |
| `Assets/AI/Scripts/TFSound.cs` | 复用 | 程序化音效，同上 |
| `Assets/AI/Scripts/TFHud.cs` | 参考 | HUD 布局思路可借，代码别直接搬 |
| `Assets/AI/Scripts/TFEnemy.cs` | 实验 | 跟 `_Project/Enemy.cs` 功能重叠 |
| `Assets/AI/Scripts/TFEnemyBullet.cs` | 实验 | 同上，跟 `Bullet.cs` 重叠 |
| `Assets/AI/Scripts/TFGame.cs` | 实验 | 波次生存循环，跟正式线的房间推进制不是一套 |
| `Assets/AI/Scripts/TFPlayer.cs` | 实验 | 弧光近战，与 GDD 手瞄冲突（Q10） |
| `Assets/AI/Scripts/TFCoreTest.cs` | 实验 | 12-04 的技术验证场景逻辑 |
| `Assets/Editor/TFCoreTestBuilder.cs` | 实验 | 一次性的场景生成器 |
| `Assets/Editor/TFSliceBuilder.cs` | 实验 | 同上 |
| `Assets/AI/Scenes/CoreTest.unity` | 实验 | 验证场景，不必进主线 |
| `Assets/AI/Scenes/Slice.unity` | 实验 | 同上 |

---

## 提交纪律

1. **`master` 永远可玩**：能打开、能 Play、不报编译错
2. **实验先开分支**（`exp/xxx`），别堆在工作区
3. **每个能跑的切片 / 里程碑节点提交一次**
4. **提交前**：打开 Unity、清空 Console、跑一遍关键流程
5. 新文件带 `.meta`，一起提交

> 现在工作区躺着 22 个未提交的切片文件。这笔债就在 T1 里还掉。

---

## 已完成

- **2026-12-08**：**M0 验收通过**（Windows 包跑通）；Q10 拍板（手瞄连射）；Q11 处置完毕（切片归档 `_Lab/`，删 19 个弃用文件）；构筑板 `TFShapeDemo` 定稿（点选放置 + 一格叠 3 层 + 按 Tab 在主场景唤出）；给 `Enemy.TakeDamage` 补命中反馈（闪色 + 击退 + 0.12s 硬直）
- **2026-12-04**：程序化垂直切片 —— 光球 + 弧光、5 波生存、三选一、起始房按 E（`Assets/AI/`）
- **2026-12-02**：正式线 —— 扇区闸门、追踪/链式模块、技能卡类型、刷怪权重、对象池
- **2026-12-02**：正式线 —— 远程怪、子弹分类、伤害逻辑、升级卡片系统
- **2026-11-24**：起始房 `StartRoom`（正式线）

---

# M1 及以后

> 等 M0 验收过了再写。**现在不写，是因为写了会骗自己。**

要点先记在 [[DECISIONS]] 的 Q04（关卡与扇区结构）、Q14（天赋方块简化）里。
