# 关卡系统设计文档

## 0. 一句话定位

> 关卡管理器 = **关卡循环引擎 + 修正表 + 对接接口**。它不关心"血量/攻击/资源"这些具体属性，只用 `statId`（字符串键）做通用表达；具体属性由实体/地图/脚本自己管、自己实现接口对上。

## 1. 职责边界（最重要的表）

|           谁           |                          管什么                          |                不管什么                |
| :--------------------: | :------------------------------------------------------: | :------------------------------------: |
|     **关卡管理器**     | 关卡循环（四步）、修正表、快照、接口定义、种子重放、交接 | ❌ 具体血量/属性/事件逻辑、实体内部数据 |
| **实体 / 地图 / 脚本** |     管真数据（血量/属性）、实现接口、写事件具体逻辑      |      ❌ 关卡流程、修正规则、优先级      |
|      **局外系统**      |                  接收交接结果、局外养成                  |            ❌ 碰关卡内部状态            |

一句话：**关卡管理器是"标准制定者"，实体/地图/脚本是"标准实现者"。**

## 2. 通用（引擎） vs 特例（数据）

|   维度   | 通用（写一次，每关通用）  |       特例（每关配置/脚本不同）        |
| :------: | :-----------------------: | :------------------------------------: |
| 关卡循环 | 开始 → 波次 → 结算 → 交接 |                   —                    |
|  修正表  |   运算规则 + 三层优先级   |            具体修正值、来源            |
|   快照   |      快照机制、重放       |              快照哪些字段              |
|   接口   |   接口签名（对接标准）    |                接口实现                |
|   波次   |             —             |           每波怪物/强度/事件           |
| 胜利条件 |             —             | 坚持 N 波 / 血量归零 / 资源上限 / 无尽 |
|   事件   |             —             |          具体事件 + 触发条件           |
| 初始配置 |             —             |         初始资源/设施/地图部署         |

**判定口诀**："每关都一样 → 进引擎；每关不同 → 进数据/脚本。"

## 3. 关卡数据模型（四步）

### 第一步：元数据

- `levelId`、`displayName`、`unlockCondition`（解锁条件）
- `repeatable`（可重复游玩）
- `seedStrategy`（随机种子策略）
- `version`、`validateChecklist`（配置校验清单）

### 第二步：初始状态 + 全局规划

- **初始数值快照**（开局从实体快照的基础值）
- `playerConfig` / `initialResource` / `initialFacilityUnlock` / `mapDeploy`
- **全局约束**：开局生效 + `revocable` 标记 + 撤销条件
- **胜利/失败条件注册**（引用 `IVictoryCondition` 实现）

### 第三步：流程推进

- **波次状态定义**（波次表、每波数据）
- **资源刷新规律**（刷新时机/类别/上限/概率）
- **规则注入时机**（什么时候把修正注入修正表）
- **事件触发**（引用 `ILevelEventTrigger` 实现）

### 第四步：结算与交接

- **判定胜负**（轮询已注册的 `IVictoryCondition`）
- **交接**：打包 `LevelResult` 给外部，局内修正/快照止于结算

## 4. 修正系统（核心机制）

TEXT



```
最终值 = Base（快照） → Add → Multiply → Override
```

|            层             |     谁定     |             说明             |
| :-----------------------: | :----------: | :--------------------------: |
|           Base            | 实体开局快照 | 真数据的快照，关内不动真数据 |
| Add / Multiply / Override |  关卡修正表  |      关卡/事件/天赋注入      |
|           Final           |   计算得出   |        业务读的最终值        |

**来源优先级**（同属性多来源冲突时）：`关卡 Override > 事件 > 天赋 > 快照`。

**关键**：关卡管理器只用 `statId`（如 `"Player.MaxHealth"`）做通用键，不硬编码"血量"；具体有哪些 statId 由实体自己暴露，附一份《标准 statId 清单》做约定即可。

## 5. 接口定义（对接标准，通用）

CSHARP



```c#
// 实体/地图/资源实现：提供基础值（真数据）
public interface ILevelModifiable
{
    float GetBaseValue(string statId);
}

// 实体实现：关卡能识别它"参与关卡"
public interface ILevelParticipant
{
    string ParticipantId { get; }
    void OnLevelStart(LevelContext context);
    void OnLevelEnd(LevelResult result);
}

// 胜利条件：策略模式，一个实现 = 一种胜利规则
public interface IVictoryCondition
{
    bool CheckVictory(LevelContext context);
}

// 关卡事件：条件触发器
public interface ILevelEventTrigger
{
    bool CheckTrigger(LevelContext context);
    void OnTrigger(LevelContext context);
}
```

`LevelContext` 是关卡管理器提供给所有接口的**只读查询窗口**：

CSHARP



```c#
public class LevelContext
{
    public int CurrentWave { get; }
    public float GetFinalValue(string statId);   // 查最终值（修正后）
    // 快照、修正表、当前波次等只读信息
}
```

## 6. 种子与重放

- 每关一个 `seed`，所有随机（刷怪/资源/掉落）从 seed 派生。
- `seed + 操作日志` = 确定性重放，正常通关**不存关卡状态**。
- 只有"中途退出恢复进度"才需要额外存快照（可选增强）。

## 7. 交接边界

- 关卡管理器只做**交接**：把 `LevelResult`（胜负 + 奖励数据）打包传出。
- 局内修正/快照/临时状态**止于结算**，不外泄。
- 外部（局外养成）怎么用 `LevelResult`，关卡管理器一概不管。

新增

1. **负值校验**：`Add` 修正可能把血量/攻击压到负值，`Apply` 里要 clamp 下限（至少 0）。
2. **永久值定义**：某些值不允许修正（比如核心血量上限），需要"不可修正"标记。
3. **状态修正（非数值）**："无敌/免疫火伤/减速"这类不是 float，是 flag，需要和数值修正分开处理（数值用 `Modifier`，状态用 `FlagModifier`）。
4. **修改权限/优先级**：哪些值允许改、哪些不允许，需要"权限"标记。



# 附录 A：标准 statId 清单

**命名约定**：`实体类型.属性名`（关卡管理器用它做通用键，不硬编码含义）。

|                        statId                        |     含义     |   来源   |
| :--------------------------------------------------: | :----------: | :------: |
|                   `Core.MaxHealth`                   | 家园核心血量 | 核心实体 |
|                  `Player.MaxHealth`                  | 玩家血量上限 |   玩家   |
|                   `Player.Attack`                    |    攻击力    |   玩家   |
|                  `Player.MoveSpeed`                  |   移动速度   |   玩家   |
|                  `Enemy.MaxHealth`                   |   怪物血量   |   怪物   |
|                    `Enemy.Attack`                    |   怪物攻击   |   怪物   |
|                  `Enemy.MoveSpeed`                   |   怪物移速   |   怪物   |
|                  `Enemy.AIStrength`                  |   AI 强度    |   怪物   |
|                  `Facility.Health`                   |   设施血量   |   设施   |
|              `Facility.ProductionRate`               |   生产速率   |   设施   |
| `Resource.Wood` / `Resource.Stone` / `Resource.Gold` |   三大资源   |   资源   |

**原则**：实体**只暴露它有的 statId**；关卡修正表**只修正存在的 statId**；没有的（如地图、天赋树暂时不做）就**不引用**，关卡不报错。



# 附录 B：关卡配置 JSON 字段

JSON



```json
{
  "levelId": "level_001",
  "displayName": "第一关",
  "unlockCondition": "",
  "repeatable": true,
  "seed": 12345,
  "version": "1.0.0",

  "initialConfig": {
    "playerMaxHealth": 500,
    "initialResources": { "Wood": 100, "Stone": 50 },
    "initialFacilityUnlock": [],
    "mapDeploy": ""
  },

  "globalConstraints": [
    { "id": "gc_001", "target": "Player.MaxHealth", "type": "Override", "value": 500, "revocable": false }
  ],

  "waves": [
    { "waveId": 1, "enemies": [ { "blueprintId": "test_AI", "count": 3, "strength": 1.0 } ], "events": [] },
    { "waveId": 2, "enemies": [ { "blueprintId": "test_AI", "count": 5, "strength": 1.2 } ], "events": [] }
  ],

  "resourceRules": [
    { "resourceId": "Wood", "refreshInterval": 10, "maxAmount": 200, "probability": 0.5 }
  ],

  "victoryConditions": [
    { "type": "SurviveWaves", "totalWaves": 3 }
  ],

  "events": [
    { "eventId": "boss_wave", "trigger": "WaveStart", "waveId": 3 }
  ]
}
```

这就是 `wave_config.json` 的"演进目标"——它不再是一张孤立的波次表，而是关卡配置里的 `waves` 数组。