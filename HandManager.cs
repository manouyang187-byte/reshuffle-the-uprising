using UnityEngine;
using System.Collections.Generic;

public class HandManager : MonoBehaviour
{
 
    public List<CardData> CurrentHand { get; private set; } = new List<CardData>();

    public event System.Action<List<CardData>> OnHandUpdated;

    public void SetNewHand(List<CardData> cards)
    {
        CurrentHand.Clear();
        CurrentHand.AddRange(cards);
        SortHandDescending();
        OnHandUpdated?.Invoke(CurrentHand);
    }
    public void RemoveCard(CardData card)
    {
        if (CurrentHand.Contains(card))
        {
            CurrentHand.Remove(card);
            SortHandDescending();
        }
    }

    public void NotifyHandUpdated()
    {
        OnHandUpdated?.Invoke(CurrentHand);
    }
   
    public int GetHandCount()
    {
        return CurrentHand.Count;
    }

  
    public void DiscardCard(CardData card)
    {
        if (CurrentHand.Contains(card))
        {
            CurrentHand.Remove(card);
            SortHandDescending();
            OnHandUpdated?.Invoke(CurrentHand);
        }
    }

    public void AddCard(CardData card)
    {
        CurrentHand.Add(card);
        SortHandDescending();
        OnHandUpdated?.Invoke(CurrentHand);
    }

 
    private void SortHandDescending()
    {
        CurrentHand.Sort((a, b) => b.Rank.CompareTo(a.Rank));
    }

}