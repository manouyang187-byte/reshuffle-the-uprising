using UnityEngine;
using System.Collections.Generic;

public class DeckManager : MonoBehaviour
{
    public static DeckManager Instance { get; private set; }

    private List<CardData> deck = new List<CardData>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            InitializeDeck();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitializeDeck()
    {
        deck.Clear();
        foreach (Suit suit in System.Enum.GetValues(typeof(Suit)))
        {
            for (int rank = 1; rank <= 13; rank++)
            {
                deck.Add(new CardData(rank, suit));
            }
        }
        ShuffleDeck();
    }

    public void ShuffleDeck()
    {
        int n = deck.Count;
        while (n > 1)
        {
            n--;
            int k = Random.Range(0, n + 1);
            CardData value = deck[k];
            deck[k] = deck[n];
            deck[n] = value;
        }
    }

    public List<CardData> DealCards(int count = 9)
    {
        if (deck.Count < count)
        {
            InitializeDeck();
        }

        List<CardData> dealtCards = new List<CardData>();
        for (int i = 0; i < count && i < deck.Count; i++)
        {
            dealtCards.Add(deck[i]);
        }
        
        deck.RemoveRange(0, dealtCards.Count);
        return dealtCards;
    }

    public CardData DrawSingleCard()
    {
        if (deck.Count == 0)
        {
            InitializeDeck();
        }
        CardData card = deck[0];
        deck.RemoveAt(0);
        return card;
    }
}
