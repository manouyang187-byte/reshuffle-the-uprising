# 重洗牌局 · Reshuffle: The Uprising

[English](README.md) · [架构说明](docs/architecture.md) · [赛项规则](docs/game-design.md) · [技术复盘](docs/retrospective.md)

**双人策略卡牌游戏 · Unity 6 · C# · 已停止开发的原型**

两名玩家分别扮演监管者和解放者，在三个赛项中争夺筹码。每个赛项都有自己的胜负规则，同一张牌对两个阵营的价值可能完全不同。例如在「铁与面包」中，监管者只计算偶数点，解放者只计算奇数点。一张提前打出的 K 可能被锁在对己方毫无贡献的赛项里。

项目尝试解决两个开发问题。一是怎样在统一的结算流程中表达不同的阵营规则，二是怎样让两台客户端从各自操作推进到双方都看得见的结算结果。

## 仓库范围

这里收录了原 Unity 工程 PokerKing 的 **92 个 C# 脚本**和 **1 份 PlayFab CloudScript 本地草稿**。项目在多人联调完成前停止开发。仓库保留业务源码，不含 Unity 场景、预制体、美术素材、第三方 SDK、应用凭据和完整云端环境，无法直接作为独立 Unity 工程运行。

## 推荐阅读顺序

| 源码入口 | 阅读重点 |
| --- | --- |
| [GunsAndBreadRule](Scripts/FightingScene/Logic/SlotRules/Act1/GunsAndBreadRule.cs) | 用一个简短例子理解阵营计分和花色奖励 |
| [SlotRuleRegistry](Scripts/FightingScene/Logic/SlotRules/SlotRuleRegistry.cs) | 如何按幕组织固定赛项和随机规则池 |
| [BattleSettler](Scripts/FightingScene/Logic/BattleSettler.cs) | 为什么先判定胜负，展示结果后再分配筹码 |
| [BattleController](Scripts/FightingScene/Controllers/BattleController.cs) | 阶段推进、玩家操作与 Photon 消息处理 |
| [BattleViewBinder](Scripts/FightingScene/Controllers/BattleViewBinder.cs) | 如何将模型变更传递到 Unity 界面 |

## 对局流程

每幕包含一个固定赛项和两个随机赛项。第二幕结束后，胜者可以选择进入第三幕加时。

| 阶段 | 时间 | 核心操作 |
| --- | --- | --- |
| 诱敌 | 40 秒 | 调整下注意向，提前放牌。阶段结束后锁定诱敌牌 |
| 增援 | 25 秒 | 揭示诱敌牌，从两组候选牌中各取一张，其余交给对手 |
| 部署 | 60 秒 | 继续出牌，允许撤回未锁定的牌 |
| 弃牌 | 按需进入，10 秒 | 将超限手牌减至 12 张 |
| 结算展示 | 10 秒 | 展示赛项结果，然后分配奖池 |

## 代码结构

[GameManager](Scripts/Core/GameManager.cs) 注册七类服务。[EventBus](Scripts/Core/EventBus.cs) 在进程内传递强类型事件，客户端之间则通过 [14 种 Photon 事件](Scripts/FightingScene/Networking/BattlePhotonEventCode.cs)交换消息。

赛项注册表通过反射发现 **15 个规则类**。各规则实现 [ISlotRule](Scripts/FightingScene/Logic/SlotRules/ISlotRule.cs)，由结算器统一调用。[角色技能注册表](Scripts/FightingScene/Logic/CharacterSkills/CharacterSkillRegistry.cs)对应 **10 个具体技能类**。大厅选角传入对局及双方技能同步仍有缺口。

| 目录 | 职责 |
| --- | --- |
| [Core](Scripts/Core) 和 [Models](Scripts/Models) | 服务注册、事件、场景切换及对局状态 |
| [logScene](Scripts/logScene) 和 [LobbyScene](Scripts/LobbyScene) | 认证、资料、选角及匹配 |
| [FightingScene](Scripts/FightingScene) | 规则、技能、阶段控制、结算、网络和视图 |
| [Services](Scripts/Services) 和 [UI](Scripts/UI) | SDK 适配、本地存储、资源加载、本地化和通用界面组件 |
| [CloudScripts](Scripts/CloudScripts) | 本地 JavaScript 草稿，无法据此推断云端部署内容 |

## 原始环境与验证范围

原工程使用 Unity 6000.1.8f1、Photon PUN 2.52、PlayFab SDK 2.229.260109、Addressables 2.6.0、Localization 1.5.11、uGUI 与 TextMeshPro，并引入 ParrelSync。构建设置依次启用了 LoginScene、LobbyScene 和 FightingScene。

阅读时可下载仓库，在 C# 编辑器中打开 Scripts。复现完整对局还需要原场景绑定、资源目录、本地化表、第三方 SDK，以及单独配置的 Photon 和 PlayFab 环境，包括 CH 虚拟货币。

本次整理只将源码注释改为英文，保留标识符、协议数值及运行时字符串，因此界面和日志中仍有中文。已用 C# 语法解析器及独立的 JavaScript 注释比对检查非注释内容。本次未进行 Unity 编译、自动化玩法测试或双客户端实测。

静态审查发现下注同步、部署撤牌、平局处理和最终结算存在风险，详见[技术复盘](docs/retrospective.md)。客户端包含直接增减 PlayFab 虚拟货币的调用，请勿连接正式经济环境。
