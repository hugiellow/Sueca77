using System.Collections;
using System.Collections.Generic;
using Mirror;

public class SuecaNetworkPlayer : NetworkBehaviour
{
    public static SuecaNetworkPlayer Local;

    [SyncVar] public int seat = -1;
    [SyncVar] public string playerName;

    // Mão guardada no servidor
    private readonly List<CardData> serverHand = new List<CardData>();

    // Cópia no cliente dono
    public readonly List<CardData> localHand = new List<CardData>();

    public override void OnStartServer()
    {
        base.OnStartServer();
        StartCoroutine(RegisterNextFrame());
    }

    // Espera um frame para o objeto já estar visível no cliente
    private IEnumerator RegisterNextFrame()
    {
        yield return null;
        SuecaGameManager.Instance.RegisterPlayer(this);
    }

    public override void OnStopServer()
    {
        if (SuecaGameManager.Instance != null)
            SuecaGameManager.Instance.UnregisterPlayer(this);

        base.OnStopServer();
    }

    public override void OnStartLocalPlayer()
    {
        Local = this;
    }

    [Server]
    public void SetHand(List<CardData> cards)
    {
        serverHand.Clear();
        serverHand.AddRange(cards);
        serverHand.Sort((a, b) => a.suit != b.suit
            ? a.suit.CompareTo(b.suit)
            : a.value.CompareTo(b.value));

        TargetSetHand(serverHand.ToArray());
    }

    [Server]
    public CardData[] GetHandForServer() => serverHand.ToArray();

    [Server]
    public bool TryRemoveCard(int index, out CardData card)
    {
        card = default;

        if (index < 0 || index >= serverHand.Count)
            return false;

        card = serverHand[index];
        serverHand.RemoveAt(index);
        TargetSetHand(serverHand.ToArray());
        return true;
    }

    [TargetRpc]
    private void TargetSetHand(CardData[] cards)
    {
        localHand.Clear();
        localHand.AddRange(cards);
    }

    [Command]
    public void CmdPlayCard(int cardIndex)
    {
        SuecaGameManager.Instance.PlayCard(this, cardIndex);
    }
}
