# Engineering retrospective

[Overview](../README.md) · [Architecture](architecture.md)

These findings come from the exported client source. The scenarios below are proposed checks for a future build. They have not been run against the hosted services.

## Where state can diverge

Most of the following paths meet in [BattleController](../Scripts/FightingScene/Controllers/BattleController.cs). Method names provide stable places to inspect the behavior.

| Path | Static observation | Proposed regression check |
| --- | --- | --- |
| Bet proposal | AdjustSlotBet updates the local slot and publishes a UI event. ReconcileBets runs on the master. No peer proposal message appears in the exported protocol. | Have only the peer raise one stake and compare the master's inputs with both resulting wallets. |
| Retracting a play | TryPlaceCard broadcasts in Lure and Deploy. TryReturnSelfCardFromSlotToHand sends LureUnplace only during Lure. | Place and retract an unlocked Deploy card. Compare both slot lists and tracker counts. |
| Act II tie | ComputeOverallWinner can return null. EnterActChoice has no timer and only the winner gets buttons. | Give each side one slot and draw the third. Check whether either player can progress. |
| Settlement | The peer normally applies pending rewards on the next phase message. A new slot list can replace old state, and the final end message takes a different path. | Compare both sides' balances after each act and after repeated delivery of an end message. |
| Character selection | Lobby selection updates local data. ResolveCharacterId reads a Photon player property whose writer is absent from this snapshot. | Choose a non-default character on each client and inspect both IDs when battle starts. |

## Account boundary

Start charges the master or an offline player, while EndBattle credits the local remainder. The [player data adapter](../Scripts/Services/PlayFab/PlayFabPlayerDataService.cs) calls PlayFab client currency APIs. The [local CloudScript draft](../Scripts/CloudScripts/main.js) accepts a reported amount. Neither file establishes the permissions or validation present in a hosted deployment.

A future design should let a trusted service record both entry payments and apply one verified result per match. A useful test would simulate one failed entry debit and a repeated settlement request, checking both balances after each operation.

## What to keep and what to separate

The rule interface is a useful test boundary. Start with the [worked scoring example](game-design.md), equal scores, empty slots and the 29/30 boundary in Foreign Intervention. Keep these checks independent of the scene.

The controller currently combines timing, local commands, network dispatch and wallet effects. A future revision could isolate phase transitions and encode the act and action identity in messages. A two-client test could then check a simple invariant after each confirmed action. Both clients should agree on public slots, stakes and payouts, even though their private hands differ.
