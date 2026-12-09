
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Card : MonoBehaviour
{
    private TMP_Text cardText;
    private Button cardButton;

    private CardData cardData;
    private Action<Card> onClick;

    private void Awake()
    {
        cardButton = GetComponent<Button>();

        if (cardButton == null)
            cardButton = GetComponentInChildren<Button>();

        cardText = GetComponentInChildren<TMP_Text>(true);

        if (cardButton != null)
        {
            cardButton.onClick.RemoveListener(HandleClick);
            cardButton.onClick.AddListener(HandleClick);
        }
        else
        {
            Debug.LogError("Não foi encontrado um Button na carta!", this);
        }

        if (cardText == null)
            Debug.LogError("Não foi encontrado um texto TextMeshPro na carta!", this);
    }

    public void Setup(CardData data, Action<Card> clickCallback)
    {
        cardData = data;
        onClick = clickCallback;

        if (cardText != null)
            cardText.text = data.GetCardName();
    }

    private void HandleClick()
    {
        onClick?.Invoke(this);
    }

    public CardData GetData()
    {
        return cardData;
    }
}
