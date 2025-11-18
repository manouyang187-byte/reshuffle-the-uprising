using UnityEngine;
using System.Collections.Generic;

public class HandManager : MonoBehaviour
{
    // �򻯣�ֻ��һ���б���������ҵ�ǰ���е������ơ�
    // �ں󱸽׶Σ�����б���ʣ�µ��ƾ��Ǻ��ơ�
    public List<CardData> CurrentHand { get; private set; } = new List<CardData>();

    // �¼������������ݱ仯ʱ��֪ͨ HandUI ����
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
    /// <summary>
    /// ��ȡ��ǰ����������
    /// </summary>
    public int GetHandCount()
    {
        return CurrentHand.Count;
    }

    // �����������ߣ���һ����
    public void DiscardCard(CardData card)
    {
        if (CurrentHand.Contains(card))
        {
            CurrentHand.Remove(card);
            SortHandDescending();
            OnHandUpdated?.Invoke(CurrentHand);
        }
    }

    // ��������/�����֡����ߣ���һ����
    public void AddCard(CardData card)
    {
        CurrentHand.Add(card);
        SortHandDescending();
        OnHandUpdated?.Invoke(CurrentHand);
    }

    /// <summary>
    /// ����������Ӵ�С������ (Rank ����)
    /// </summary>
    private void SortHandDescending()
    {
        CurrentHand.Sort((a, b) => b.Rank.CompareTo(a.Rank));
    }

}