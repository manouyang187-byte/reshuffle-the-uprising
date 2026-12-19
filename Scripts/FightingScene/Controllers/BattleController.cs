using System;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using PokerKing.Core;
using PokerKing.FightingSceneNS.Events;
using PokerKing.FightingSceneNS.Logic;
using PokerKing.FightingSceneNS.Networking;
using PokerKing.FightingSceneNS.Logic.CharacterSkills;
using PokerKing.FightingSceneNS.Logic.SlotRules;
using PokerKing.Models;
using PokerKing.Services.PlayFab;
using UnityEngine;

namespace PokerKing.FightingSceneNS.Controllers
{
    /// <summary>
    /// Coordinates a battle on the local client.
    ///
    /// Multiplayer coordination
    ///   Matchmaking stores the master's faction in the room properties.
    ///   Start resolves the local faction and publishes BattleSetupCompletedEvent.
    ///   The master advances the phase on timeout or when both players finish.
    ///     The peer mirrors <see cref="BattlePhotonEventCode.AdvancePhase"/> to avoid advancing twice.
    ///
    /// Betting
    ///   During Lure, the controls adjust proposed bets without charging chips.
    ///   ReconcileBets collects stakes when Reinforce starts.
    ///     The view hides the controls and displays the settled amounts.
    ///   In Act III only the losing side can adjust bets.
    ///     Any remainder goes to the fixed slot and the winner matches each stake as funds allow.
    ///
    /// There is no full snapshot for reconnects or mid-match joins. Restart from the lobby.
    /// </summary>
    [RequireComponent(typeof(PhotonView))]
    public class BattleController : MonoBehaviourPunCallbacks, IOnEventCallback
    {
        [SerializeField] private PhaseTimerController timer;

        private BattleModel _battle;
        private readonly BattleSettler _settler = new BattleSettler();
        private IPlayerDataService _playerData;
        private bool _isMaster;

        /// <summary>Winners are known but <see cref="BattleSettler.ApplyWinnerRewards"/> has yet to pay out.</summary>
        private bool _awaitingSettlementRewards;

        /// <summary>Destination for the next hand card during Lure or Deploy.</summary>
        private int? _selectedBoardSlotIndex;

        // Act II outcome and Act III variant
        private Faction? _act2Winner;
        private bool _isAct3Tinder;        // True when the regulator chose overtime (Tinder).

        // Candidates for the two reinforcement choices.
        private readonly List<CardModel> _reinforceArea1 = new List<CardModel>(2);
        private readonly List<CardModel> _reinforceArea2 = new List<CardModel>(2);
        private bool _reinforceArea1Picked;
        private bool _reinforceArea2Picked;

        // The discard panel handles overflow and skill costs.
        private enum DiscardMode { None, ForcedOverflow, SkillActivation }
        private DiscardMode _discardMode = DiscardMode.None;
        private SkillContext _pendingSkillCtx;
        /// <summary>Wait for a slot when the skill needs a target without a discard cost.</summary>
        private bool _awaitingSkillSlotPick;

        /// <summary>Track the last mirrored deal so repeated phase messages cannot deal twice.</summary>
        private ActNumber? _lastMirroredDealAct;

        public BattleModel Battle => _battle;
        public bool IsAct3Tinder => _isAct3Tinder;

        /// <summary>The selected placement area, or null if none is selected.</summary>
        public int? SelectedBoardSlotIndex => _selectedBoardSlotIndex;

        /// <summary>Allow hover enlargement while hand cards can be played.</summary>
        public bool ShouldEnableHandCardHoverEffects()
        {
            return _battle != null
                   && (_battle.CurrentPhase == BattlePhase.Lure || _battle.CurrentPhase == BattlePhase.Deploy);
        }

        // ============== Lifecycle ==============

        private void Awake()
        {
            if (timer == null) timer = gameObject.AddComponent<PhaseTimerController>();
            SlotRuleRegistry.EnsureInitialized();
            CharacterSkillRegistry.EnsureInitialized();
        }

        public override void OnEnable() { base.OnEnable(); PhotonNetwork.AddCallbackTarget(this); }
        public override void OnDisable() { base.OnDisable(); PhotonNetwork.RemoveCallbackTarget(this); }

        private void Start()
        {
            _playerData = ServiceLocator.Get<IPlayerDataService>();
            _isMaster = PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient;

            BootstrapBattle();
            EventBus.Publish(new BattleSetupCompletedEvent
            {
                SelfFaction = _battle.Self.Faction,
                EnemyFaction = _battle.Opponent != null ? _battle.Opponent.Faction : Opposite(_battle.Self.Faction)
            });
            // Refresh the tracker panel as cards change state.
            _battle.DiscardPile.OnRecorded += (card, owner) =>
            {
                if (!card.IsJoker)
                {
                    EventBus.Publish(new DiscardRecordedEvent
                    {
                        Rank = (int)card.Rank, Suit = card.Suit, Owner = owner
                    });
                }
            };
            _battle.DiscardPile.OnJokerStatusChanged += () => EventBus.Publish(new JokerStatusChangedEvent
            {
                JokerXStatus = _battle.DiscardPile.JokerXStatus,
                JokerRStatus = _battle.DiscardPile.JokerRStatus
            });
            PublishSkillAvailability();

            if (_isMaster || !PhotonNetwork.InRoom)
            {
                ChargeEntryFee();
                BeginAct(ActNumber.Act1);
            }
        }

        // Battle setup

        private void BootstrapBattle()
        {
            _battle = new BattleModel();
            _lastMirroredDealAct = null;

            var selfFaction = ResolveOwnFaction();
            _battle.Self = new BattleSideState
            {
                PlayFabId = _playerData?.Current?.PlayFabId ?? "local",
                DisplayName = PhotonNetwork.NickName ?? "Player",
                Faction = selfFaction,
                CharacterId = ResolveCharacterId(PhotonNetwork.LocalPlayer),
                Chips = Constants.EntryChipsCost
            };

            BattleSideState opponent = null;
            if (PhotonNetwork.InRoom)
            {
                foreach (var p in PhotonNetwork.PlayerListOthers)
                {
                    opponent = new BattleSideState
                    {
                        PlayFabId = p.UserId,
                        DisplayName = p.NickName,
                        Faction = Opposite(selfFaction),
                        CharacterId = ResolveCharacterId(p),
                        Chips = Constants.EntryChipsCost
                    };
                    break;
                }
            }
            _battle.Opponent = opponent ?? new BattleSideState
            {
                DisplayName = "AI",
                Faction = Opposite(selfFaction),
                Chips = Constants.EntryChipsCost
            };
        }

        /// <summary>Derive the local faction from the master's room property.</summary>
        private Faction ResolveOwnFaction()
        {
            if (!PhotonNetwork.InRoom) return Faction.Regulator;
            var props = PhotonNetwork.CurrentRoom?.CustomProperties;
            if (props != null && props.TryGetValue(Constants.PhotonRoomPropMasterFaction, out var v) && v is int i)
            {
                var masterFaction = (Faction)i;
                return PhotonNetwork.IsMasterClient ? masterFaction : Opposite(masterFaction);
            }
            return PhotonNetwork.IsMasterClient ? Faction.Regulator : Faction.Liberator;
        }

        private string ResolveCharacterId(Player p)
        {
            if (p?.CustomProperties != null && p.CustomProperties.TryGetValue("character", out var v) && v is string s)
                return s;
            return null;
        }

        private static Faction Opposite(Faction f)
            => f == Faction.Regulator ? Faction.Liberator : Faction.Regulator;

        private void ChargeEntryFee()
        {
            _playerData?.ModifyChips(-Constants.EntryChipsCost,
                _ => Debug.Log("[Battle] 入场费已扣除"),
                err => Debug.LogWarning($"[Battle] 入场费扣除失败：{err}"));
        }

        // Acts and phases

        private void BeginAct(ActNumber act)
        {
            _battle.CurrentAct = act;

            // Choose the slots for this act.
            var rules = act == ActNumber.Act3 ? PickRulesForAct3() : PickRulesForAct(act);
            _battle.Slots.Clear();
            foreach (var r in rules)
            {
                _battle.Slots.Add(new SlotModel
                {
                    RuleId = r.RuleId,
                    LocalizationCode = r.LocalizationCode,
                    ImageKey = r.ImageKey,
                    IsFixed = r.IsFixed,
                    RegulatorBet = Constants.SlotMinBet,   // Display the minimum stake initially.
                    LiberatorBet = Constants.SlotMinBet,
                    Pot = 0
                });
            }
            BroadcastSlots();

            // Adjust the Act III deal if the losing side needs chips.
            int dealCount = GetDealCountForActStart(act);

            // Notify the view of the new slots.
            foreach (var s in _battle.Slots) EventBus.Publish(new SlotUpdatedEvent { Slot = s });

            // Entering Lure publishes the act introduction through the shared transition handler.
            // Both the master and the peer receive the same local UI event.

            // Deal the opening hand.
            EnsureDeck();
            DealHandSelf(dealCount);

            // Enter Lure.
            EnterPhase(BattlePhase.Lure, Constants.PhaseLureSeconds);
        }

        // Slot selection

        private List<ISlotRule> PickRulesForAct(ActNumber act)
        {
            var all = SlotRuleRegistry.GetByAct(act);
            var fixedRule = SlotRuleRegistry.GetFixed(act);
            var pool = new List<ISlotRule>();
            foreach (var r in all) if (!r.IsFixed) pool.Add(r);
            ShuffleInPlace(pool);

            var ret = new List<ISlotRule>(3);
            if (fixedRule != null) ret.Add(fixedRule);
            for (int i = 0; i < pool.Count && ret.Count < 3; i++) ret.Add(pool[i]);
            return ret;
        }

        /// <summary>
        /// Act III also draws two random rules alongside its fixed rule.
        /// </summary>
        private List<ISlotRule> PickRulesForAct3() => PickRulesForAct(ActNumber.Act3);

        private void ShuffleInPlace<T>(List<T> list)
        {
            int seedBase = PhotonNetwork.CurrentRoom?.GetHashCode() ?? UnityEngine.Random.Range(int.MinValue, int.MaxValue);
            var rng = new System.Random(seedBase ^ (int)_battle.CurrentAct);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        /// <summary>Compute the opening deal for both local and mirrored act starts.</summary>
        private int GetDealCountForActStart(ActNumber act)
        {
            int dealCount = act == ActNumber.Act1 ? Constants.DealCountAct1
                          : act == ActNumber.Act2 ? Constants.DealCountAct2 : Constants.DealCountAct3;
            if (act == ActNumber.Act3) dealCount = ApplyAct3LoserTopUp(dealCount);
            return dealCount;
        }

        // Act III chip top-up and deal penalty

        /// <summary>
        /// Each four-chip top-up costs the losing side one opening card.
        /// Stop at twelve or more chips and return the local deal size.
        /// </summary>
        private int ApplyAct3LoserTopUp(int defaultDealCount)
        {
            var loserFaction = _act2Winner.HasValue ? Opposite(_act2Winner.Value) : (Faction?)null;
            var loserSide = loserFaction.HasValue ? _battle.GetSide(loserFaction.Value) : null;
            if (loserSide == null) return defaultDealCount;

            int dealForLoser = defaultDealCount;
            while (loserSide.Chips < 12)
            {
                loserSide.Chips += 4;
                dealForLoser = Mathf.Max(1, dealForLoser - 1);
            }
            // Only reduce the local deal when this client lost.
            return _battle.Self == loserSide ? dealForLoser : defaultDealCount;
        }

        // Dealing

        private void EnsureDeck()
        {
            if (_battle.Deck == null || _battle.Deck.Count == 0)
            {
                int seed = (PhotonNetwork.CurrentRoom?.Name?.GetHashCode() ?? UnityEngine.Random.Range(int.MinValue, int.MaxValue))
                           ^ _battle.Self.Faction.GetHashCode();
                _battle.Deck = DeckFactory.CreateShuffledDeck(seed, _battle.Self.Faction);
            }
        }

        private void DealHandSelf(int n)
        {
            EnsureDeck();
            var drawn = DeckFactory.Draw(_battle.Deck, n);
            _battle.Self.Hand.AddRange(drawn);
            // Track each joker locally and tell the peer which side holds it.
            foreach (var c in drawn)
            {
                if (c.Suit == CardSuit.JokerX || c.Suit == CardSuit.JokerR)
                {
                    _battle.DiscardPile.MarkJokerInHand(c.Suit, toSelf: true);
                    if (PhotonNetwork.InRoom)
                    {
                        PhotonNetwork.RaiseEvent(BattlePhotonEventCode.JokerInHand, new int[] { (int)c.Suit, /*toSelf=*/0 },
                            new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
                    }
                }
            }
            EventBus.Publish(new HandUpdatedEvent { Side = _battle.Self.Faction, Hand = _battle.Self.Hand });
            EventBus.Publish(new DeckCountChangedEvent { Act = _battle.CurrentAct, DeckRemaining = _battle.Deck.Count });
            BroadcastHandCount();
        }

        private void BroadcastHandCount()
        {
            if (!PhotonNetwork.InRoom) return;
            PhotonNetwork.RaiseEvent(BattlePhotonEventCode.HandCount, _battle.Self.Hand.Count,
                new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
        }

        // Phase transitions

        private void EnterPhase(BattlePhase phase, float seconds)
        {
            if (phase == BattlePhase.Reinforce)
            {
                if (!PhotonNetwork.InRoom || PhotonNetwork.IsMasterClient)
                    ReconcileBets();
                StartReinforcePhase();
            }

            ApplyPhaseTransitionEffects(phase, seconds);
            RaiseAdvancePhaseEvent();
        }

        /// <summary>Reveal the opponent's locked Lure cards as Reinforce begins.</summary>
        private void RevealOpponentLureCardsOnBoard()
        {
            if (_battle?.Slots == null || _battle.Opponent == null) return;
            var oppFac = _battle.Opponent.Faction;
            foreach (var slot in _battle.Slots)
            {
                foreach (var c in slot.GetCards(oppFac))
                {
                    if (c.IsLocked)
                        c.IsRevealed = true;
                }

                EventBus.Publish(new SlotUpdatedEvent { Slot = slot });
            }
        }

        /// <summary>
        /// Update local UI and timers on either client.
        /// Only the master reconciles bets in <see cref="EnterPhase"/> during online play.
        /// </summary>
        private void ApplyPhaseTransitionEffects(BattlePhase phase, float seconds)
        {
            _battle.CurrentPhase = phase;
            _battle.PhaseTimerSeconds = seconds;

            _battle.Self.HasEndedTurn = false;
            if (_battle.Opponent != null) _battle.Opponent.HasEndedTurn = false;

            if (phase == BattlePhase.Discard) _discardMode = DiscardMode.ForcedOverflow;

            if (_discardMode == DiscardMode.SkillActivation)
            {
                var pendingSkill = GetSelfSkill();
                if (pendingSkill == null || pendingSkill.TriggerPhase != phase)
                    CancelSkillActivation();
            }

            if (_awaitingSkillSlotPick)
            {
                var slotPickSkill = GetSelfSkill();
                if (slotPickSkill == null || slotPickSkill.TriggerPhase != phase)
                    ClearAwaitingSkillSlotPickIfNeeded();
            }

            _battle.OpponentTurnStatus = OpponentTurnStatus.Waiting;
            EventBus.Publish(new OpponentTurnStatusEvent { Status = OpponentTurnStatus.Waiting });

            if (phase != BattlePhase.Lure && phase != BattlePhase.Deploy)
            {
                _selectedBoardSlotIndex = null;
                ClearAwaitingSkillSlotPickIfNeeded();
            }

            if (phase == BattlePhase.Lure)
                EventBus.Publish(new ActIntroEvent { Act = _battle.CurrentAct, IsAct3Tinder = _isAct3Tinder });

            EventBus.Publish(new PhaseChangedEvent
            {
                NewPhase = phase,
                Act = _battle.CurrentAct,
                DurationSeconds = seconds,
                SelfCanBet = ComputeSelfCanBet(phase)
            });

            if (phase == BattlePhase.Reinforce)
                RevealOpponentLureCardsOnBoard();

            PublishSkillAvailability();
            BroadcastHandCount();
            EventBus.Publish(new DeckCountChangedEvent { Act = _battle.CurrentAct, DeckRemaining = _battle.Deck?.Count ?? 0 });
            timer.Begin(seconds, OnPhaseTimeout);
        }

        /// <summary>Broadcast the new phase and include the winner during ActChoice.</summary>
        private void RaiseAdvancePhaseEvent()
        {
            if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient) return;
            var extra = -1;
            if (_battle.CurrentPhase == BattlePhase.ActChoice && _act2Winner.HasValue)
                extra = (int)_act2Winner.Value;
            PhotonNetwork.RaiseEvent(BattlePhotonEventCode.AdvancePhase,
                new int[] { (int)_battle.CurrentPhase, (int)_battle.CurrentAct, extra },
                new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
        }

        /// <summary>Deal once on the peer when the master announces Lure.</summary>
        private void ClientMirrorDealIfSlaveLure(ActNumber act, BattlePhase phase)
        {
            if (!PhotonNetwork.InRoom || PhotonNetwork.IsMasterClient) return;
            if (phase != BattlePhase.Lure) return;
            if (_lastMirroredDealAct == act) return;
            _lastMirroredDealAct = act;
            EnsureDeck();
            DealHandSelf(GetDealCountForActStart(act));
        }

        private bool ComputeSelfCanBet(BattlePhase phase)
        {
            if (phase != BattlePhase.Lure) return false;
            if (_battle.CurrentAct != ActNumber.Act3) return true;
            return IsSelfAct3Loser();
        }

        private bool IsSelfAct3Loser()
        {
            if (!_act2Winner.HasValue) return false;
            return _battle.Self.Faction != _act2Winner.Value;
        }

        private void OnPhaseTimeout()
        {
            // Only the master handles online timeouts to prevent duplicate transitions.
            if (PhotonNetwork.InRoom && !PhotonNetwork.IsMasterClient) return;
            switch (_battle.CurrentPhase)
            {
                case BattlePhase.Lure:      EnterPhase(BattlePhase.Reinforce, Constants.PhaseReinforceSeconds); break;
                case BattlePhase.Reinforce: FinalizeReinforcePhase();
                                            EnterPhase(BattlePhase.Deploy, Constants.PhaseDeploySeconds); break;
                case BattlePhase.Deploy:
                    if (_battle.Self.Hand.Count > Constants.HandCardLimit) EnterPhase(BattlePhase.Discard, 10f);
                    else BeginSettlementReview();
                    break;
                case BattlePhase.Discard:   AutoDiscardOverflow(); BeginSettlementReview(); break;
                case BattlePhase.Settle:    CommitSettlementProgress(); break;
            }
        }

        // Player actions

        public void EndTurn()
        {
            _battle.Self.HasEndedTurn = true;
            // Tell the peer that this player has finished.
            if (PhotonNetwork.InRoom)
            {
                PhotonNetwork.RaiseEvent(BattlePhotonEventCode.OpponentEndTurn, null,
                    new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
            }
            if (_battle.Opponent != null && _battle.Opponent.HasEndedTurn)
            {
                timer.Stop();
                if (!PhotonNetwork.InRoom || PhotonNetwork.IsMasterClient)
                    OnPhaseTimeout();
            }
        }

        public bool TryPlaceCard(CardModel card, int slotIndex)
        {
            if (card == null || slotIndex < 0 || slotIndex >= _battle.Slots.Count) return false;
            if (_battle.CurrentPhase != BattlePhase.Lure && _battle.CurrentPhase != BattlePhase.Deploy) return false;

            if (!_battle.Self.Hand.Remove(card)) return false;
            var slot = _battle.Slots[slotIndex];
            slot.GetCards(_battle.Self.Faction).Add(card);
            if (_battle.CurrentPhase == BattlePhase.Lure) card.IsLocked = true;

            // Track the played card and send its record to the peer.
            _battle.DiscardPile.Record(card, _battle.Self.Faction);
            BroadcastDiscardRecord(card, _battle.Self.Faction);

            EventBus.Publish(new HandUpdatedEvent { Side = _battle.Self.Faction, Hand = _battle.Self.Hand });
            EventBus.Publish(new SlotUpdatedEvent { Slot = slot });
            BroadcastHandCount();

            if ((_battle.CurrentPhase == BattlePhase.Lure || _battle.CurrentPhase == BattlePhase.Deploy)
                && PhotonNetwork.InRoom)
            {
                PhotonNetwork.RaiseEvent(BattlePhotonEventCode.LurePlace, new int[] { slotIndex, (int)card.Suit, (int)card.Rank },
                    new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
            }
            return true;
        }

        /// <summary>Select a placement area. Select it again to clear the selection.</summary>
        public void SetSelectedBoardSlot(int? slotIndex)
        {
            if (_battle == null) return;
            if (_battle.CurrentPhase != BattlePhase.Lure && _battle.CurrentPhase != BattlePhase.Deploy)
            {
                _selectedBoardSlotIndex = null;
                return;
            }

            if (slotIndex.HasValue && (slotIndex.Value < 0 || slotIndex.Value >= _battle.Slots.Count))
                return;

            _selectedBoardSlotIndex = slotIndex;
        }

        public void ToggleSelectedBoardSlot(int slotIndex)
        {
            if (_battle?.CurrentPhase != BattlePhase.Lure && _battle?.CurrentPhase != BattlePhase.Deploy) return;
            if (slotIndex < 0 || slotIndex >= _battle.Slots.Count) return;
            if (_selectedBoardSlotIndex.HasValue && _selectedBoardSlotIndex.Value == slotIndex)
                _selectedBoardSlotIndex = null;
            else
                _selectedBoardSlotIndex = slotIndex;
        }

        public void ClearSelectedBoardSlot() => _selectedBoardSlotIndex = null;

        /// <summary>Play a hand card into the selected slot.</summary>
        public bool TryPlaceCardAtSelectedSlot(CardModel card)
        {
            if (!_selectedBoardSlotIndex.HasValue || card == null) return false;
            var ph = _battle.CurrentPhase;
            if (ph != BattlePhase.Lure && ph != BattlePhase.Deploy) return false;
            return TryPlaceCard(card, _selectedBoardSlotIndex.Value);
        }

        /// <summary>
        /// During Lure a returned card unlocks. During Deploy only unlocked cards can return.
        /// </summary>
        public bool TryReturnSelfCardFromSlotToHand(CardModel card, int slotIndex)
        {
            if (card == null) return false;
            var ph = _battle.CurrentPhase;
            if (ph != BattlePhase.Lure && ph != BattlePhase.Deploy) return false;
            if (ph == BattlePhase.Deploy && card.IsLocked) return false;
            if (slotIndex < 0 || slotIndex >= _battle.Slots.Count) return false;

            var slot = _battle.Slots[slotIndex];
            var pile = slot.GetCards(_battle.Self.Faction);
            if (!pile.Remove(card)) return false;

            _battle.Self.Hand.Add(card);
            bool wasLureLocked = ph == BattlePhase.Lure && card.IsLocked;
            if (wasLureLocked)
                card.IsLocked = false;

            if (!_battle.DiscardPile.TryUndoRecord(card, _battle.Self.Faction, _battle.Self.Faction))
            {
                pile.Add(card);
                _battle.Self.Hand.Remove(card);
                if (wasLureLocked)
                    card.IsLocked = true;
                return false;
            }

            BroadcastDiscardUndo(card, _battle.Self.Faction);

            if (ph == BattlePhase.Lure && PhotonNetwork.InRoom)
            {
                PhotonNetwork.RaiseEvent(BattlePhotonEventCode.LureUnplace,
                    new[] { slotIndex, (int)card.Suit, (int)card.Rank },
                    new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
            }

            EventBus.Publish(new HandUpdatedEvent { Side = _battle.Self.Faction, Hand = _battle.Self.Hand });
            EventBus.Publish(new SlotUpdatedEvent { Slot = slot });
            BroadcastHandCount();
            return true;
        }

        private void BroadcastDiscardRecord(CardModel card, Faction owner)
        {
            if (!PhotonNetwork.InRoom) return;
            PhotonNetwork.RaiseEvent(BattlePhotonEventCode.DiscardRecord, new int[] { (int)card.Suit, (int)card.Rank, (int)owner },
                new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
        }

        private void BroadcastDiscardUndo(CardModel card, Faction owner)
        {
            if (!PhotonNetwork.InRoom || card == null) return;
            PhotonNetwork.RaiseEvent(BattlePhotonEventCode.DiscardUndo, new[] { (int)card.Suit, (int)card.Rank, (int)owner },
                new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
        }

        /// <summary>
        /// Move one betting tier while the local player can bet in Lure.
        /// ReconcileBets charges chips later.
        /// Reject increases that would put the combined stake over budget.
        /// </summary>
        public bool AdjustSlotBet(int slotIndex, int delta)
        {
            if (_battle.CurrentPhase != BattlePhase.Lure) return false;
            if (_battle.CurrentAct == ActNumber.Act3 && !IsSelfAct3Loser()) return false;
            if (slotIndex < 0 || slotIndex >= _battle.Slots.Count) return false;

            var slot = _battle.Slots[slotIndex];
            int currentBet = slot.GetBet(_battle.Self.Faction);
            var tiers = Constants.GetBetTiers(_battle.CurrentAct);
            int currentIdx = System.Array.IndexOf(tiers, currentBet);
            if (currentIdx < 0) currentIdx = 0;
            int newIdx = Mathf.Clamp(currentIdx + delta, 0, tiers.Length - 1);
            if (newIdx == currentIdx) return false;

            int newBet = tiers[newIdx];

            // Check the combined stake across all slots.
            int newTotal = 0;
            for (int i = 0; i < _battle.Slots.Count; i++)
            {
                newTotal += i == slotIndex ? newBet : _battle.Slots[i].GetBet(_battle.Self.Faction);
            }
            if (newTotal > _battle.Self.Chips) return false;

            slot.SetBet(_battle.Self.Faction, newBet);
            EventBus.Publish(new SlotUpdatedEvent { Slot = slot });
            return true;
        }

        /// <summary>
        /// Handle confirmation from the discard panel.
        /// Route the selection to skill activation or overflow handling.
        /// </summary>
        public void ConfirmDiscard(List<CardModel> cards)
        {
            if (cards == null) cards = new List<CardModel>();

            if (_discardMode == DiscardMode.SkillActivation)
            {
                ConfirmSkillSelection(cards);
                return;
            }

            // Remain in forced discard until the hand fits the limit.
            foreach (var c in cards)
            {
                if (_battle.Self.Hand.Remove(c))
                {
                    _battle.DiscardPile.Record(c, _battle.Self.Faction);
                    BroadcastDiscardRecord(c, _battle.Self.Faction);
                }
            }
            EventBus.Publish(new HandUpdatedEvent { Side = _battle.Self.Faction, Hand = _battle.Self.Hand });
            BroadcastHandCount();

            if (_battle.CurrentPhase == BattlePhase.Discard
                && _battle.Self.Hand.Count <= Constants.HandCardLimit)
            {
                _discardMode = DiscardMode.None;
                timer.Stop();
                if (!PhotonNetwork.InRoom || PhotonNetwork.IsMasterClient)
                    BeginSettlementReview();
            }
        }

        // Skill activation

        /// <summary>Start, execute or cancel a skill from the same button.</summary>
        public void ToggleSkillActivation()
        {
            if (_awaitingSkillSlotPick)
            {
                ClearAwaitingSkillSlotPickIfNeeded();
                return;
            }
            if (_discardMode == DiscardMode.SkillActivation)
            {
                CancelSkillActivation();
                return;
            }
            if (_discardMode == DiscardMode.ForcedOverflow) return;

            var skill = GetSelfSkill();
            if (skill == null) return;
            var ctx = MakeSkillContext();
            if (!skill.CanUse(ctx)) return;

            if (skill.RequiredDiscardCount == 0 && !skill.NeedsTargetSlot)
            {
                if (skill.Execute(ctx))
                    PublishSkillAvailability();
                return;
            }

            if (skill.NeedsTargetSlot && skill.RequiredDiscardCount == 0)
            {
                _awaitingSkillSlotPick = true;
                _pendingSkillCtx = ctx;
                EventBus.Publish(new SkillModeChangedEvent
                {
                    Open = true,
                    CharacterId = skill.CharacterId,
                    RequiredDiscardCount = 0,
                    AwaitingBoardSlotPick = true
                });
                return;
            }

            _discardMode = DiscardMode.SkillActivation;
            _pendingSkillCtx = ctx;
            EventBus.Publish(new SkillModeChangedEvent
            {
                Open = true,
                CharacterId = skill.CharacterId,
                RequiredDiscardCount = skill.RequiredDiscardCount,
                AwaitingBoardSlotPick = false
            });
        }

        public void CancelSkillActivation()
        {
            if (_awaitingSkillSlotPick)
            {
                ClearAwaitingSkillSlotPickIfNeeded();
                return;
            }
            if (_discardMode != DiscardMode.SkillActivation) return;
            _discardMode = DiscardMode.None;
            _pendingSkillCtx = null;
            EventBus.Publish(new SkillModeChangedEvent { Open = false, AwaitingBoardSlotPick = false });
        }

        /// <summary>Submit a board target for a skill with no discard cost.</summary>
        public bool TrySubmitSkillTargetSlot(int slotIndex)
        {
            if (!_awaitingSkillSlotPick || _pendingSkillCtx == null || _battle == null) return false;
            if (slotIndex < 0 || slotIndex >= _battle.Slots.Count) return false;

            var skill = GetSelfSkill();
            if (skill == null || !skill.NeedsTargetSlot || skill.RequiredDiscardCount != 0)
            {
                ClearAwaitingSkillSlotPickIfNeeded();
                return false;
            }

            _pendingSkillCtx.TargetSlot = _battle.Slots[slotIndex];
            _pendingSkillCtx.Phase = _battle.CurrentPhase;
            if (!skill.ValidateContext(_pendingSkillCtx))
            {
                Debug.LogWarning("[Skill] 所选赛项不满足条件。");
                return false;
            }
            if (!skill.Execute(_pendingSkillCtx))
            {
                Debug.LogWarning("[Skill] Execute 返回 false。");
                return false;
            }

            _awaitingSkillSlotPick = false;
            _pendingSkillCtx = null;
            EventBus.Publish(new SkillModeChangedEvent { Open = false, AwaitingBoardSlotPick = false });
            PublishSkillAvailability();
            return true;
        }

        /// <summary>Cancel pending slot selection when the player clicks the background.</summary>
        public bool TryCancelAwaitingSkillBoardSlotPick()
        {
            if (!_awaitingSkillSlotPick) return false;
            ClearAwaitingSkillSlotPickIfNeeded();
            return true;
        }

        private void ClearAwaitingSkillSlotPickIfNeeded()
        {
            if (!_awaitingSkillSlotPick) return;
            _awaitingSkillSlotPick = false;
            _pendingSkillCtx = null;
            EventBus.Publish(new SkillModeChangedEvent { Open = false, AwaitingBoardSlotPick = false });
        }

        private void ConfirmSkillSelection(List<CardModel> cards)
        {
            if (_pendingSkillCtx == null)
            {
                _discardMode = DiscardMode.None;
                EventBus.Publish(new SkillModeChangedEvent { Open = false, AwaitingBoardSlotPick = false });
                return;
            }
            var skill = GetSelfSkill();
            if (skill == null)
            {
                CancelSkillActivation();
                return;
            }

            _pendingSkillCtx.SelectedCards.Clear();
            _pendingSkillCtx.SelectedCards.AddRange(cards);
            _pendingSkillCtx.SelectedCard = cards.Count > 0 ? cards[0] : null;

            // Keep the panel open so the player can correct an invalid selection.
            if (!skill.ValidateContext(_pendingSkillCtx))
            {
                Debug.LogWarning("[Skill] 选牌不满足条件，请重新选择。");
                return;
            }
            if (!skill.Execute(_pendingSkillCtx))
            {
                Debug.LogWarning("[Skill] Execute 返回 false。");
                return;
            }

            // Record spent cards, reset the selection and refresh the hand.
            foreach (var c in cards)
            {
                _battle.DiscardPile.Record(c, _battle.Self.Faction);
                BroadcastDiscardRecord(c, _battle.Self.Faction);
            }
            _discardMode = DiscardMode.None;
            _pendingSkillCtx = null;
            EventBus.Publish(new HandUpdatedEvent { Side = _battle.Self.Faction, Hand = _battle.Self.Hand });
            EventBus.Publish(new SkillModeChangedEvent { Open = false, AwaitingBoardSlotPick = false });
            PublishSkillAvailability();
        }

        /// <summary>Whether the skill button can be used now.</summary>
        public bool CanActivateSkillNow()
        {
            var skill = GetSelfSkill();
            if (skill == null) return false;
            return skill.CanUse(MakeSkillContext());
        }

        public string SelfCharacterId => _battle?.Self?.CharacterId;

        // Skill helpers

        private ICharacterSkill GetSelfSkill()
        {
            if (_battle?.Self == null) return null;
            if (string.IsNullOrEmpty(_battle.Self.CharacterId)) return null;
            return CharacterSkillRegistry.Get(_battle.Self.CharacterId);
        }

        private SkillContext MakeSkillContext() => new SkillContext
        {
            Battle = _battle,
            Self = _battle.Self,
            Opponent = _battle.Opponent,
            Phase = _battle.CurrentPhase
        };

        private void PublishSkillAvailability()
        {
            EventBus.Publish(new SkillAvailabilityEvent
            {
                CanActivate = CanActivateSkillNow(),
                CharacterId = SelfCharacterId
            });
        }

        public void OnReinforcePick(int areaIndex, CardModel pickedModel)
        {
            if (pickedModel == null) return;
            if (areaIndex == 0 && !_reinforceArea1Picked)
            {
                _reinforceArea1Picked = true;
                _reinforceArea1.RemoveAll(c => c.Uid == pickedModel.Uid);
                AddCardToHand(pickedModel);
            }
            else if (areaIndex == 1 && !_reinforceArea2Picked)
            {
                _reinforceArea2Picked = true;
                _reinforceArea2.RemoveAll(c => c.Uid == pickedModel.Uid);
                pickedModel.IsRevealed = true;
                AddCardToHand(pickedModel);
            }
        }

        // Reinforcement and bet reconciliation

        /// <summary>
        /// Collect stakes at the start of Reinforce using the current act's rules.
        ///   Acts I and II use the midpoint of the proposed stakes, capped by both balances.
        ///   Act III assigns spare chips to the fixed slot and requires matching bets.
        /// </summary>
        private void ReconcileBets()
        {
            if (_battle.CurrentAct == ActNumber.Act3 && _act2Winner.HasValue)
                ReconcileBetsAct3();
            else
                ReconcileBetsRegular();

            // Broadcast the master's snapshot.
            BroadcastBetSnapshot();
        }

        /// <summary>
        /// Compute the integer midpoint of the two Lure proposals.
        /// Both sides pay the smallest of that midpoint and the two balances. Double it for the pot.
        /// </summary>
        private void ReconcileBetsRegular()
        {
            var regSide = _battle.GetSide(Faction.Regulator);
            var libSide = _battle.GetSide(Faction.Liberator);

            foreach (var slot in _battle.Slots)
            {
                int ix = slot.RegulatorBet;
                int ir = slot.LiberatorBet;

                int midpoint = (ix + ir) / 2;
                int pay = Mathf.Min(midpoint, regSide?.Chips ?? 0, libSide?.Chips ?? 0);

                slot.RegulatorBet = pay;
                slot.LiberatorBet = pay;
                slot.Pot = pay * 2;

                if (regSide != null) regSide.Chips -= pay;
                if (libSide != null) libSide.Chips -= pay;
            }
        }

        private void ReconcileBetsAct3()
        {
            var winnerFaction = _act2Winner.Value;
            var loserFaction = Opposite(winnerFaction);
            var winnerSide = _battle.GetSide(winnerFaction);
            var loserSide = _battle.GetSide(loserFaction);
            if (winnerSide == null || loserSide == null) return;

            // Assign uncommitted chips to the fixed slot.
            int loserPlanned = 0;
            int fixedSlotIdx = -1;
            for (int i = 0; i < _battle.Slots.Count; i++)
            {
                loserPlanned += _battle.Slots[i].GetBet(loserFaction);
                if (_battle.Slots[i].IsFixed) fixedSlotIdx = i;
            }
            int leftover = loserSide.Chips - loserPlanned;
            if (leftover > 0 && fixedSlotIdx >= 0)
            {
                var fixSlot = _battle.Slots[fixedSlotIdx];
                fixSlot.SetBet(loserFaction, fixSlot.GetBet(loserFaction) + leftover);
            }

            // Match each stake up to the winner's remaining balance.
            foreach (var slot in _battle.Slots)
            {
                int loserBet = slot.GetBet(loserFaction);
                int winnerActual = Mathf.Min(loserBet, winnerSide.Chips);
                slot.SetBet(winnerFaction, winnerActual);
                winnerSide.Chips -= winnerActual;
                loserSide.Chips -= Mathf.Min(loserBet, loserSide.Chips);
                slot.Pot += loserBet + winnerActual; // Add the stakes to the pot.
            }
        }

        private void StartReinforcePhase()
        {
            _reinforceArea1.Clear();
            _reinforceArea2.Clear();
            _reinforceArea1Picked = false;
            _reinforceArea2Picked = false;

            EnsureDeck();
            for (int i = 0; i < 2 && _battle.Deck.Count > 0; i++)
            {
                var c = _battle.Deck.Dequeue(); c.IsRevealed = true; _reinforceArea1.Add(c);
            }
            if (_battle.Deck.Count > 0) { var c = _battle.Deck.Dequeue(); c.IsRevealed = true; _reinforceArea2.Add(c); }
            if (_battle.Deck.Count > 0) { var c = _battle.Deck.Dequeue(); c.IsRevealed = false; _reinforceArea2.Add(c); }

            EventBus.Publish(new ReinforceChoiceReadyEvent
            {
                Area1Cards = new List<CardModel>(_reinforceArea1),
                Area2Cards = new List<CardModel>(_reinforceArea2)
            });
        }

        private void FinalizeReinforcePhase()
        {
            if (!_reinforceArea1Picked && _reinforceArea1.Count > 0)
            {
                var auto = _reinforceArea1[0]; _reinforceArea1.RemoveAt(0); AddCardToHand(auto);
                _reinforceArea1Picked = true;
            }
            if (!_reinforceArea2Picked && _reinforceArea2.Count > 0)
            {
                var auto = _reinforceArea2[0]; _reinforceArea2.RemoveAt(0); auto.IsRevealed = true; AddCardToHand(auto);
                _reinforceArea2Picked = true;
            }

            var unpickedForOpponent = new List<CardModel>(2);
            foreach (var c in _reinforceArea1) unpickedForOpponent.Add(c);
            foreach (var c in _reinforceArea2) { c.IsRevealed = true; unpickedForOpponent.Add(c); }
            _reinforceArea1.Clear();
            _reinforceArea2.Clear();

            EventBus.Publish(new ReinforceGiftToOpponentVisualEvent { Cards = new List<CardModel>(unpickedForOpponent) });

            if (PhotonNetwork.InRoom && PhotonNetwork.IsConnected)
                SendCardsToOpponent(unpickedForOpponent);
            else if (_battle.Opponent != null) _battle.Opponent.Hand.AddRange(unpickedForOpponent);
        }

        private void AddCardToHand(CardModel c)
        {
            _battle.Self.Hand.Add(c);
            EventBus.Publish(new HandUpdatedEvent { Side = _battle.Self.Faction, Hand = _battle.Self.Hand });
        }

        // ============== Discard / Settle ==============

        private void AutoDiscardOverflow()
        {
            int over = _battle.Self.Hand.Count - Constants.HandCardLimit;
            if (over <= 0) return;
            _battle.Self.Hand.Sort((a, b) => a.RawPoint.CompareTo(b.RawPoint));
            _battle.Self.Hand.RemoveRange(0, over);
            EventBus.Publish(new HandUpdatedEvent { Side = _battle.Self.Faction, Hand = _battle.Self.Hand });
        }

        private void BeginSettlementReview()
        {
            if (PhotonNetwork.InRoom && !PhotonNetwork.IsMasterClient) return;

            _settler.EvaluateWinners(_battle);
            _awaitingSettlementRewards = true;
            EnterPhase(BattlePhase.Settle, Constants.PhaseSettlementSeconds);
            RaiseAdvancePhaseEvent();
        }

        /// <summary>Pay out and advance after the review timer expires or both players finish.</summary>
        private void CommitSettlementProgress()
        {
            if (PhotonNetwork.InRoom && !PhotonNetwork.IsMasterClient) return;
            if (!_awaitingSettlementRewards) return;

            var settledAct = _battle.CurrentAct;
            var result = _settler.ApplyWinnerRewards(_battle);
            _awaitingSettlementRewards = false;

            EventBus.Publish(new SettlementEvent { Act = settledAct, Result = result });

            _battle.Self.HasEndedTurn = false;
            if (_battle.Opponent != null) _battle.Opponent.HasEndedTurn = false;

            AdvanceAfterSettlement();
        }

        private void AdvanceAfterSettlement()
        {
            switch (_battle.CurrentAct)
            {
                case ActNumber.Act1:
                    BeginAct(ActNumber.Act2);
                    break;
                case ActNumber.Act2:
                    _act2Winner = ComputeOverallWinner();
                    EnterActChoice();
                    break;
                default:
                    EndBattle();
                    break;
            }
        }

        /// <summary>Reveal every face-down card for settlement review.</summary>
        public void RevealAllCardsOnBoardForSettlementUi()
        {
            if (_battle?.Slots == null) return;
            foreach (var slot in _battle.Slots)
            {
                foreach (var c in slot.RegulatorCards) c.IsRevealed = true;
                foreach (var c in slot.LiberatorCards) c.IsRevealed = true;
                EventBus.Publish(new SlotUpdatedEvent { Slot = slot });
            }
        }

        private Faction? ComputeOverallWinner()
        {
            int xWins = 0, rWins = 0;
            foreach (var s in _battle.Slots)
            {
                if (s.Winner == Faction.Regulator) xWins++;
                else if (s.Winner == Faction.Liberator) rWins++;
            }
            if (xWins == rWins) return null;
            return xWins > rWins ? Faction.Regulator : Faction.Liberator;
        }

        private void EnterActChoice()
        {
            ApplyPhaseTransitionEffects(BattlePhase.ActChoice, 0f);
            bool selfIsWinner = _act2Winner.HasValue && _battle.Self.Faction == _act2Winner.Value;
            EventBus.Publish(new ActChoiceEvent { SelfIsWinner = selfIsWinner });
            RaiseAdvancePhaseEvent();
        }

        /// <summary>Handle the winner's overtime request.</summary>
        public void RequestOvertime()
        {
            if (_battle.CurrentPhase != BattlePhase.ActChoice) return;
            // Only the winning side may choose.
            if (!_act2Winner.HasValue || _battle.Self.Faction != _act2Winner.Value) return;

            _isAct3Tinder = _act2Winner.Value == Faction.Regulator; // Regulator overtime selects Tinder.

            if (PhotonNetwork.InRoom && !PhotonNetwork.IsMasterClient)
            {
                PhotonNetwork.RaiseEvent(BattlePhotonEventCode.RequestOvertime, new[] { _isAct3Tinder ? 1 : 0 },
                    new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient }, SendOptions.SendReliable);
                return;
            }

            if (PhotonNetwork.IsMasterClient && PhotonNetwork.InRoom)
            {
                PhotonNetwork.RaiseEvent(BattlePhotonEventCode.Act3Mode, new int[] { _isAct3Tinder ? 1 : 0 },
                    new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
            }
            BeginAct(ActNumber.Act3);
        }

        /// <summary>Finish after Act III or when the winner declines overtime.</summary>
        public void EndBattle()
        {
            _battle.CurrentPhase = BattlePhase.GameOver;
            int finalChips = _battle.Self.Chips;
            EventBus.Publish(new BattleEndedEvent { Winner = ComputeOverallWinner(), FinalChips = finalChips });

            _playerData?.ModifyChips(finalChips, _ => { }, err => Debug.LogWarning(err));

            if (PhotonNetwork.InRoom)
            {
                if (_isMaster) PhotonNetwork.RaiseEvent(BattlePhotonEventCode.OpponentEndBattle, null,
                    new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
                PhotonNetwork.LeaveRoom();
            }
            GameManager.Instance.SceneLoader.LoadScene(Constants.SceneLobby);
        }

        // Photon synchronization

        private void BroadcastSlots()
        {
            if (!_isMaster) return;
            var ids = new string[_battle.Slots.Count];
            for (int i = 0; i < _battle.Slots.Count; i++) ids[i] = _battle.Slots[i].RuleId;
            PhotonNetwork.RaiseEvent(BattlePhotonEventCode.SlotsGenerated, ids,
                new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
        }

        private void BroadcastBetSnapshot()
        {
            if (!_isMaster || !PhotonNetwork.InRoom) return;
            int n = _battle.Slots.Count;
            var arr = new int[n * 3 + 2];
            for (int i = 0; i < n; i++)
            {
                arr[i * 3 + 0] = _battle.Slots[i].RegulatorBet;
                arr[i * 3 + 1] = _battle.Slots[i].LiberatorBet;
                arr[i * 3 + 2] = _battle.Slots[i].Pot;
            }

            var reg = _battle.GetSide(Faction.Regulator);
            var lib = _battle.GetSide(Faction.Liberator);
            arr[n * 3 + 0] = reg?.Chips ?? 0;
            arr[n * 3 + 1] = lib?.Chips ?? 0;

            PhotonNetwork.RaiseEvent(BattlePhotonEventCode.BetSnapshot, arr,
                new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);

            EventBus.Publish(new BattleWalletSyncedEvent());
        }

        private void SendCardsToOpponent(List<CardModel> cards)
        {
            if (cards == null || cards.Count == 0) return;
            var arr = new int[cards.Count * 2];
            for (int i = 0; i < cards.Count; i++)
            { arr[i * 2] = (int)cards[i].Suit; arr[i * 2 + 1] = (int)cards[i].Rank; }
            PhotonNetwork.RaiseEvent(BattlePhotonEventCode.ReinforceUnpicked, arr,
                new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
        }

        public void OnEvent(EventData photonEvent)
        {
            switch (photonEvent.Code)
            {
                case BattlePhotonEventCode.SlotsGenerated:
                    if (PhotonNetwork.IsMasterClient) break;
                    var ids = (string[])photonEvent.CustomData;
                    _battle.Slots.Clear();
                    foreach (var id in ids)
                    {
                        var rule = SlotRuleRegistry.Get(id);
                        if (rule == null) continue;
                        _battle.Slots.Add(new SlotModel
                        {
                            RuleId = rule.RuleId,
                            LocalizationCode = rule.LocalizationCode,
                            ImageKey = rule.ImageKey,
                            IsFixed = rule.IsFixed,
                            RegulatorBet = Constants.SlotMinBet,
                            LiberatorBet = Constants.SlotMinBet,
                            Pot = 0
                        });
                    }
                    foreach (var s in _battle.Slots) EventBus.Publish(new SlotUpdatedEvent { Slot = s });
                    break;

                case BattlePhotonEventCode.AdvancePhase:
                    if (PhotonNetwork.IsMasterClient) break;
                    var arr = (int[])photonEvent.CustomData;
                    if (arr == null || arr.Length < 2) break;
                    var phase = (BattlePhase)arr[0];
                    var act = (ActNumber)arr[1];
                    var extra = arr.Length >= 3 ? arr[2] : -1;

                    var previousPhase = _battle.CurrentPhase;
                    var settledActSnapshot = _battle.CurrentAct;

                    if (_awaitingSettlementRewards
                        && previousPhase == BattlePhase.Settle
                        && phase != BattlePhase.Settle)
                    {
                        var res = _settler.ApplyWinnerRewards(_battle);
                        _awaitingSettlementRewards = false;
                        EventBus.Publish(new SettlementEvent { Act = settledActSnapshot, Result = res });
                        _battle.Self.HasEndedTurn = false;
                        if (_battle.Opponent != null) _battle.Opponent.HasEndedTurn = false;
                    }

                    _battle.CurrentAct = act;
                    if (phase == BattlePhase.ActChoice)
                        _act2Winner = extra >= 0 ? (Faction)extra : null;

                    ClientMirrorDealIfSlaveLure(act, phase);

                    if (phase == BattlePhase.Reinforce)
                        StartReinforcePhase();

                    if (!PhotonNetwork.IsMasterClient
                        && previousPhase == BattlePhase.Reinforce
                        && phase == BattlePhase.Deploy)
                    {
                        FinalizeReinforcePhase();
                    }

                    if (phase == BattlePhase.Settle)
                    {
                        _settler.EvaluateWinners(_battle);
                        _awaitingSettlementRewards = true;
                    }

                    ApplyPhaseTransitionEffects(phase, GetDefaultPhaseSeconds(phase));

                    if (phase == BattlePhase.ActChoice)
                    {
                        bool selfIsWinner = _act2Winner.HasValue && _battle.Self.Faction == _act2Winner.Value;
                        EventBus.Publish(new ActChoiceEvent { SelfIsWinner = selfIsWinner });
                    }
                    break;

                case BattlePhotonEventCode.RequestOvertime:
                    if (!PhotonNetwork.IsMasterClient) break;
                    var ox = (int[])photonEvent.CustomData;
                    _isAct3Tinder = ox != null && ox.Length > 0 && ox[0] == 1;
                    PhotonNetwork.RaiseEvent(BattlePhotonEventCode.Act3Mode, new int[] { _isAct3Tinder ? 1 : 0 },
                        new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
                    BeginAct(ActNumber.Act3);
                    break;

                case BattlePhotonEventCode.ReinforceUnpicked:
                    var data = (int[])photonEvent.CustomData;
                    int count = data.Length / 2;
                    for (int i = 0; i < count; i++)
                    {
                        var c = new CardModel
                        {
                            Uid = $"opp-rein-{System.Guid.NewGuid():N}",
                            Suit = (CardSuit)data[i * 2],
                            Rank = (CardRank)data[i * 2 + 1],
                            IsRevealed = true
                        };
                        _battle.Self.Hand.Add(c);
                    }
                    EventBus.Publish(new HandUpdatedEvent { Side = _battle.Self.Faction, Hand = _battle.Self.Hand });
                    break;

                case BattlePhotonEventCode.Act3Mode:
                    var modeArr = (int[])photonEvent.CustomData;
                    _isAct3Tinder = modeArr.Length > 0 && modeArr[0] == 1;
                    break;

                case BattlePhotonEventCode.BetSnapshot:
                    var bs = (int[])photonEvent.CustomData;
                    if (bs == null) break;
                    int slotCnt = _battle.Slots.Count;
                    int slotPayloadLen = slotCnt * 3;
                    if (bs.Length < slotPayloadLen) break;
                    for (int i = 0; i < slotCnt; i++)
                    {
                        _battle.Slots[i].RegulatorBet = bs[i * 3];
                        _battle.Slots[i].LiberatorBet = bs[i * 3 + 1];
                        _battle.Slots[i].Pot = bs[i * 3 + 2];
                        EventBus.Publish(new SlotUpdatedEvent { Slot = _battle.Slots[i] });
                    }

                    if (bs.Length >= slotPayloadLen + 2)
                    {
                        var regSide = _battle.GetSide(Faction.Regulator);
                        var libSide = _battle.GetSide(Faction.Liberator);
                        if (regSide != null) regSide.Chips = bs[slotPayloadLen];
                        if (libSide != null) libSide.Chips = bs[slotPayloadLen + 1];
                    }

                    EventBus.Publish(new BattleWalletSyncedEvent());
                    break;

                case BattlePhotonEventCode.LurePlace:
                    var lp = (int[])photonEvent.CustomData;
                    if (lp == null || lp.Length < 3 || _battle.Opponent == null) break;
                    int lureSi = lp[0];
                    if (lureSi < 0 || lureSi >= _battle.Slots.Count) break;
                    var oppLureCard = new CardModel
                    {
                        Uid = $"lure-sync-{Guid.NewGuid():N}",
                        Suit = (CardSuit)lp[1],
                        Rank = (CardRank)lp[2],
                        IsRevealed = false,
                        IsLocked = true
                    };
                    _battle.Slots[lureSi].GetCards(_battle.Opponent.Faction).Add(oppLureCard);
                    EventBus.Publish(new SlotUpdatedEvent { Slot = _battle.Slots[lureSi] });
                    break;

                case BattlePhotonEventCode.DiscardUndo:
                    var du = (int[])photonEvent.CustomData;
                    if (du == null || du.Length < 3) break;
                    var ghost = new CardModel { Suit = (CardSuit)du[0], Rank = (CardRank)du[1] };
                    var actorFac = (Faction)du[2];
                    _battle.DiscardPile.TryUndoRecord(ghost, actorFac, _battle.Self.Faction);
                    break;

                case BattlePhotonEventCode.LureUnplace:
                    var lu = (int[])photonEvent.CustomData;
                    if (lu == null || lu.Length < 3 || _battle.Opponent == null) break;
                    int usi = lu[0];
                    if (usi < 0 || usi >= _battle.Slots.Count) break;
                    var oppPile = _battle.Slots[usi].GetCards(_battle.Opponent.Faction);
                    CardModel lureRm = null;
                    foreach (var c in oppPile)
                    {
                        if (c != null && c.Suit == (CardSuit)lu[1] && c.Rank == (CardRank)lu[2])
                        {
                            lureRm = c;
                            break;
                        }
                    }

                    if (lureRm != null)
                    {
                        oppPile.Remove(lureRm);
                        EventBus.Publish(new SlotUpdatedEvent { Slot = _battle.Slots[usi] });
                    }

                    break;

                case BattlePhotonEventCode.OpponentEndBattle:
                    EndBattle();
                    break;

                case BattlePhotonEventCode.HandCount:
                    if (photonEvent.CustomData is int cnt)
                    {
                        _battle.OpponentHandCount = cnt;
                        EventBus.Publish(new OpponentHandCountEvent { Count = cnt });
                    }
                    break;

                case BattlePhotonEventCode.OpponentEndTurn:
                    if (_battle.Opponent != null) _battle.Opponent.HasEndedTurn = true;
                    _battle.OpponentTurnStatus = OpponentTurnStatus.ActionComplete;
                    EventBus.Publish(new OpponentTurnStatusEvent { Status = OpponentTurnStatus.ActionComplete });
                    if (_battle.Self != null && _battle.Self.HasEndedTurn)
                    {
                        timer.Stop();
                        if (!PhotonNetwork.InRoom || PhotonNetwork.IsMasterClient)
                            OnPhaseTimeout();
                    }
                    break;

                case BattlePhotonEventCode.DiscardRecord:
                    var dr = (int[])photonEvent.CustomData;
                    if (dr != null && dr.Length >= 3)
                    {
                        var c = new CardModel
                        {
                            Suit = (CardSuit)dr[0],
                            Rank = (CardRank)dr[1],
                            IsRevealed = true
                        };
                        _battle.DiscardPile.Record(c, (Faction)dr[2]);
                    }
                    break;

                case BattlePhotonEventCode.JokerInHand:
                    var ji = (int[])photonEvent.CustomData;
                    if (ji != null && ji.Length >= 2)
                    {
                        // A zero flag identifies the sender as the joker holder.
                        var jokerSuit = (CardSuit)ji[0];
                        bool senderIsSelfOnSenderSide = ji[1] == 0;
                        bool toSelfHere = !senderIsSelfOnSenderSide; // Reverse the sender's perspective.
                        _battle.DiscardPile.MarkJokerInHand(jokerSuit, toSelfHere);
                    }
                    break;
            }
        }

        private float GetDefaultPhaseSeconds(BattlePhase phase) => phase switch
        {
            BattlePhase.Lure => Constants.PhaseLureSeconds,
            BattlePhase.Reinforce => Constants.PhaseReinforceSeconds,
            BattlePhase.Deploy => Constants.PhaseDeploySeconds,
            BattlePhase.Discard => 10f,
            BattlePhase.Settle => Constants.PhaseSettlementSeconds,
            _ => 0f
        };
    }
}
