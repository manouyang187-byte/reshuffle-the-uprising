using PokerKing.Models;
using TMPro;
using UnityEngine;

namespace PokerKing.FightingSceneNS.Views
{
    /// <summary>
    /// Tracker row for a single rank from ace through king.
    /// CardsPanelView creates thirteen rows at runtime.
    ///
    /// Each column counts hearts, spades, diamonds and clubs.
    ///   NumberShow combines both factions.
    ///   X_NumberShowed counts regulator cards.
    ///   R_NumberShowed counts liberator cards.
    ///
    /// NumberIs labels the rank in the total column.
    /// Awake resolves child names and warns if a reference is missing.
    ///   NumberIs                 (TMP_Text)
    ///   NumberShow/Heart..Club   (TMP_Text × 4)
    ///   X_NumberShowed/...       (TMP_Text × 4)
    ///   R_NumberShowed/...       (TMP_Text × 4)
    /// </summary>
    public class AtoKItemView : MonoBehaviour
    {
        [SerializeField] private TMP_Text numberIs;

        [Header("Total column (X + R)")]
        [SerializeField] private TMP_Text totalHeart;
        [SerializeField] private TMP_Text totalSpade;
        [SerializeField] private TMP_Text totalDiamond;
        [SerializeField] private TMP_Text totalClub;

        [Header("X column")]
        [SerializeField] private TMP_Text xHeart;
        [SerializeField] private TMP_Text xSpade;
        [SerializeField] private TMP_Text xDiamond;
        [SerializeField] private TMP_Text xClub;

        [Header("R column")]
        [SerializeField] private TMP_Text rHeart;
        [SerializeField] private TMP_Text rSpade;
        [SerializeField] private TMP_Text rDiamond;
        [SerializeField] private TMP_Text rClub;

        public int Rank { get; private set; }

        private void Awake()
        {
            if (numberIs == null) numberIs = FindText("NumberIs");

            if (totalHeart == null)   totalHeart = FindText("NumberShow/Heart");
            if (totalSpade == null)   totalSpade = FindText("NumberShow/Spade");
            if (totalDiamond == null) totalDiamond = FindText("NumberShow/Diamond");
            if (totalClub == null)    totalClub = FindText("NumberShow/Club");

            if (xHeart == null)   xHeart   = FindText("X_NumberShowed/Heart");
            if (xSpade == null)   xSpade   = FindText("X_NumberShowed/Spade");
            if (xDiamond == null) xDiamond = FindText("X_NumberShowed/Diamond");
            if (xClub == null)    xClub    = FindText("X_NumberShowed/Club");

            if (rHeart == null)   rHeart   = FindText("R_NumberShowed/Heart");
            if (rSpade == null)   rSpade   = FindText("R_NumberShowed/Spade");
            if (rDiamond == null) rDiamond = FindText("R_NumberShowed/Diamond");
            if (rClub == null)    rClub    = FindText("R_NumberShowed/Club");
        }

        public void SetRank(int rank)
        {
            Rank = rank;
            if (numberIs != null) numberIs.text = RankShortName(rank);
        }

        /// <summary>Refresh when the panel opens or a new card is recorded.</summary>
        public void Refresh(DiscardPileTracker tracker)
        {
            if (tracker == null) return;
            Set(totalHeart,   tracker.CountTotal(Rank, CardSuit.Heart));
            Set(totalSpade,   tracker.CountTotal(Rank, CardSuit.Spade));
            Set(totalDiamond, tracker.CountTotal(Rank, CardSuit.Diamond));
            Set(totalClub,    tracker.CountTotal(Rank, CardSuit.Club));

            Set(xHeart,   tracker.CountByFaction(Rank, CardSuit.Heart,   Faction.Regulator));
            Set(xSpade,   tracker.CountByFaction(Rank, CardSuit.Spade,   Faction.Regulator));
            Set(xDiamond, tracker.CountByFaction(Rank, CardSuit.Diamond, Faction.Regulator));
            Set(xClub,    tracker.CountByFaction(Rank, CardSuit.Club,    Faction.Regulator));

            Set(rHeart,   tracker.CountByFaction(Rank, CardSuit.Heart,   Faction.Liberator));
            Set(rSpade,   tracker.CountByFaction(Rank, CardSuit.Spade,   Faction.Liberator));
            Set(rDiamond, tracker.CountByFaction(Rank, CardSuit.Diamond, Faction.Liberator));
            Set(rClub,    tracker.CountByFaction(Rank, CardSuit.Club,    Faction.Liberator));
        }

        // Internal helpers

        private static void Set(TMP_Text t, int v) { if (t != null) t.text = v.ToString(); }

        private TMP_Text FindText(string path)
        {
            var t = transform.Find(path);
            return t != null ? t.GetComponent<TMP_Text>() : null;
        }

        private static string RankShortName(int rank) => rank switch
        {
            1  => "A",
            11 => "J",
            12 => "Q",
            13 => "K",
            _  => rank.ToString()
        };
    }
}
