# Architecture

[Overview](../README.md) · [Rule catalog](game-design.md) · [Review notes](retrospective.md)

## From login to a match

[GameManager](../Scripts/Core/GameManager.cs) registers persistence before localization so the language service can read preferences at startup. Controllers resolve services through [ServiceLocator](../Scripts/Core/ServiceLocator.cs). This keeps SDK access behind interfaces in the login and lobby flows, although tests must initialize global state.

[LoginController](../Scripts/logScene/Controllers/LoginController.cs) attempts a stored custom ID or accepts an email sign-in, then requests the player profile. [LobbyController](../Scripts/LobbyScene/Controllers/LobbyController.cs) checks the cached balance before matchmaking. [PhotonMatchmakingService](../Scripts/Services/Photon/PhotonMatchmakingService.cs) tries a random room first. If joining fails, it creates a two-player room with a randomly chosen master faction.

## Following a card play

```mermaid
sequenceDiagram
    participant V as BattleViewBinder
    participant C as BattleController
    participant M as BattleModel
    participant E as EventBus
    participant P as Photon peer
    V->>C: TryPlaceCard
    C->>M: Move card from hand into slot
    C->>M: Record the play
    C->>E: HandUpdated and SlotUpdated
    E->>V: Refresh local views
    C->>P: LurePlace with slot, suit and rank
```

The diagram follows a successful local play and omits auxiliary notifications. [BattleController](../Scripts/FightingScene/Controllers/BattleController.cs) checks the phase, slot index and hand membership. It locks Lure cards and updates the [discard tracker](../Scripts/Models/DiscardPileTracker.cs). The receiving client reconstructs a separate card object. The transmitted tuple does not include the original card UID.

## Two communication paths

| Scope | Mechanism | Example |
| --- | --- | --- |
| Same Unity process | [EventBus](../Scripts/Core/EventBus.cs) dispatches typed delegates | A hand update causes the binder to refresh the local view |
| Between clients | [Photon event codes](../Scripts/FightingScene/Networking/BattlePhotonEventCode.cs) and payloads | The master broadcasts the phase and act through AdvancePhase |

A local event alone cannot update the peer. The proposed bet path illustrates why this distinction matters. See the [review notes](retrospective.md).

## Rules and settlement

[SlotRuleRegistry](../Scripts/FightingScene/Logic/SlotRules/SlotRuleRegistry.cs) indexes implementations by rule ID and act. [BattleSettler](../Scripts/FightingScene/Logic/BattleSettler.cs) applies pending skill effects, resolves each slot and records pending payout adjustments. The review interval lets the UI reveal outcomes before balances change. Applying rewards consumes the pending amounts and clears temporary overrides.

## Resource lifetime

[AddressablesAssetService](../Scripts/Services/Assets/AddressablesAssetService.cs) caches operation handles by path. Multiple views can await the same load. A view can stop using the result without cancelling the underlying operation for other consumers. GameManager can release the service's handles on scene unload. [LocalizationService](../Scripts/Services/Localization/LocalizationService.cs) restores the preferred locale and detaches its callbacks on disposal.
