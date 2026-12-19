# Game design and rule catalog

[Overview](../README.md) · [Architecture](architecture.md)

The code calls the two factions **X** (regulators) and **R** (liberators). Each side builds its own 54-card deck. An act starts with five cards before any overtime adjustment. Lure plays become commitments, while Deploy plays remain movable until settlement.

## Worked example

In [Guns and Bread](../Scripts/FightingScene/Logic/SlotRules/Act1/GunsAndBreadRule.cs), suppose X plays the eight of clubs and a king of hearts. R plays the seven of diamonds and a ten of spades. Assume no skill overrides.

| Side | Scoring cards | Ignored cards | Points |
| --- | --- | --- | ---: |
| X | Eight of clubs | King of hearts | 8 |
| R | Seven of diamonds | Ten of spades | 7 |

X wins by one point. The club adds two chips to the winner's payout. The diamond on the losing side grants no bonus. The rule records the adjustment in the resolution context, leaving the actual balance change to the settlement step.

## Rule pools

The controller selects the fixed rule and two alternatives from the same act. These names follow the implementation classes. Earlier design notes use different numbering for some slots.

| Act | Fixed rule | Random pool |
| --- | --- | --- |
| [I](../Scripts/FightingScene/Logic/SlotRules/Act1) | Silent Checkpoint | Guns and Bread, Assassination, Corrupt Council, Gunpowder Plot |
| [II](../Scripts/FightingScene/Logic/SlotRules/Act2) | Regicide | Siege Ladder, Voice of People, Grand Rally, Burning Capital |
| [III](../Scripts/FightingScene/Logic/SlotRules/Act3) | Foreign Intervention | Hall of Mirrors, New Order, Twisted Statute, Breadline |

[Siege Ladder](../Scripts/FightingScene/Logic/SlotRules/Act2/SiegeLadderRule.cs) ranks triples and pairs for X against runs for R. [Foreign Intervention](../Scripts/FightingScene/Logic/SlotRules/Act3/ForeignInterventionRule.cs) switches both the winning criterion and the pot split at a combined value of 30.

## Characters and overtime

The [roster](../Scripts/LobbyScene/Data/CharacterCatalog.cs) defines five characters per faction. The [skill implementations](../Scripts/FightingScene/Logic/CharacterSkills/Stub/PlaceholderSkills.cs) include effects that consume cards, change scoring or move a card before evaluation. Their presence does not demonstrate a complete networked skill flow.

The controller compares slot wins in Act II to select the overtime decision maker. Act III shifts control of proposed stakes to the losing side. The [review notes](retrospective.md) cover unresolved ties and synchronization limits.
