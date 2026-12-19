# Reshuffle: The Uprising

[简体中文](README.zh-CN.md) · [Architecture](docs/architecture.md) · [Game rules](docs/game-design.md) · [Engineering retrospective](docs/retrospective.md)

**Two-player strategy card game · Unity 6 · C# · Inactive prototype**

Two players compete over three slots on a shared board. Each slot has its own scoring rule, and the two factions can score the same hand differently. In *Guns and Bread*, for example, the regulator scores even ranks while the liberator scores odd ranks. Committing a high card early can leave it locked in a slot where it scores nothing.

This project explored how to express those asymmetric rules in code and coordinate two clients as a match moves from hidden commitments to a public result.

## Reading the source

This repository preserves the application scripts from the **PokerKing** Unity project. Development stopped before the online match flow was fully integrated. The snapshot includes **92 C# files** and **one PlayFab CloudScript draft**. The original Unity scenes, prefabs, artwork, SDKs, credentials and hosted services are outside this snapshot. It cannot be opened as a standalone Unity project.

| Start here | What to look for |
| --- | --- |
| [GunsAndBreadRule](Scripts/FightingScene/Logic/SlotRules/Act1/GunsAndBreadRule.cs) | One small example of asymmetric scoring and a winner-specific bonus |
| [SlotRuleRegistry](Scripts/FightingScene/Logic/SlotRules/SlotRuleRegistry.cs) | How the controller finds one fixed rule and a pool of alternatives for each act |
| [BattleSettler](Scripts/FightingScene/Logic/BattleSettler.cs) | Why the game evaluates winners before it changes player balances |
| [BattleController](Scripts/FightingScene/Controllers/BattleController.cs) | Phase transitions, local actions and Photon event handling |
| [BattleViewBinder](Scripts/FightingScene/Controllers/BattleViewBinder.cs) | How a change in the model reaches the Unity interface |

## Match flow

Each act starts with one fixed slot and two randomly selected slots. The first two acts lead to a choice about overtime. The third act is optional.

```mermaid
flowchart TD
    A[Deal and select slots] --> B[Lure · 40 s]
    B --> C[Reinforce · 25 s]
    C --> D[Deploy · 60 s]
    D --> E{Hand over limit?}
    E -->|Yes| F[Discard]
    E -->|No| G[Review outcomes · 10 s]
    F --> G
    G --> H[Apply rewards]
```

- **Lure** lets players propose stakes and place cards that will lock when the phase ends.
- **Reinforce** reveals the locked cards. Each player chooses one card from each of two pairs and sends the remaining cards to the opponent.
- **Deploy** lets players place more cards or take back unlocked plays. The hand limit is 12.
- **Settlement** separates a visible review period from the later distribution of each pot.

## Implementation

The [game manager](Scripts/Core/GameManager.cs) registers seven services. Scene controllers coordinate input and application state. The [typed event bus](Scripts/Core/EventBus.cs) carries local notifications, while [14 Photon event codes](Scripts/FightingScene/Networking/BattlePhotonEventCode.cs) identify messages between peers.

The rule registry discovers **15 slot rules** by reflection. Each rule evaluates a slot through the same [interface](Scripts/FightingScene/Logic/SlotRules/ISlotRule.cs). A separate [skill registry](Scripts/FightingScene/Logic/CharacterSkills/CharacterSkillRegistry.cs) discovers **10 character skill classes**. The path from lobby selection to synchronized skill use remains incomplete.

| Directory | Responsibility |
| --- | --- |
| [Core](Scripts/Core) and [Models](Scripts/Models) | Service registry, events, scene loading and mutable game state |
| [logScene](Scripts/logScene) and [LobbyScene](Scripts/LobbyScene) | Authentication, player profile, character selection and matchmaking |
| [FightingScene](Scripts/FightingScene) | Rules, skills, phase control, settlement, networking and views |
| [Services](Scripts/Services) and [UI](Scripts/UI) | SDK adapters, local persistence, asset loading, localization and shared UI helpers |
| [CloudScripts](Scripts/CloudScripts) | A local JavaScript draft whose deployment status is unknown |

## Original environment

The original project used Unity **6000.1.8f1**, Photon PUN **2.52**, PlayFab SDK **2.229.260109**, Addressables **2.6.0**, Localization **1.5.11**, uGUI and TextMeshPro. The build settings enabled LoginScene, LobbyScene and FightingScene in that order. ParrelSync was included for multi-client development.

To explore the snapshot, clone or download this repository and open the Scripts directory in a C# editor. Start with the rule example above. Reproducing a match requires the original scene bindings, asset catalogs, localization tables, SDKs and independently configured Photon and PlayFab environments, including the CH virtual currency. Installing the packages alone will not recreate those dependencies.

## Status and verification

This is a source review snapshot. The portfolio export changed comments to English while preserving executable code, identifiers, runtime strings and protocol values. Some UI and diagnostic strings therefore remain in Chinese.

The export was checked against the local scripts with a C# syntax parser and a separate JavaScript comment comparison. No Unity build, automated gameplay suite or two-client session was run for this export. Static review identified risks in bet propagation, card retraction, tie handling and final payouts. The [retrospective](docs/retrospective.md) describes the evidence and proposed tests.

The client contains direct PlayFab currency calls. The [CloudScript draft](Scripts/CloudScripts/main.js) is included for context. It does not establish what is deployed on PlayFab. Do not connect this prototype to a live economy.
