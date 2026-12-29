using System.Collections;
using System.Collections.Generic;
using Mirror;

public class SuecaNetworkPlayer : NetworkBehaviour
{
    public static SuecaNetworkPlayer Local;

    [SyncVar] public int seat = -1;
    [SyncVar] public string playerName;
    [SyncVar] public int team = -1;

    // Todos os jogadores conhecidos neste cliente
    public static readonly List<SuecaNetworkPlayer> All = new List<SuecaNetworkPlayer>();

    public override void OnStartClient() => All.Add(this);
    public override void OnStopClient() => All.Remove(this);

    public static string NameAt(int seat)
    {
        SuecaNetworkPlayer p = All.Find(x => x.seat == seat);
        return p != null ? p.playerName : "";
    }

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
        string chosen = playerName;
        SuecaGameManager.Instance.RegisterPlayer(this);

        // O nome escolhido pode ter chegado antes do registo
        if (!string.IsNullOrEmpty(chosen))
            playerName = chosen;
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

        if (!string.IsNullOrWhiteSpace(LobbyUI.PlayerName))
            CmdSetName(LobbyUI.PlayerName);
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
    private void CmdSetName(string newName)
    {
        newName = (newName ?? "").Trim();

        if (newName.Length > 0)
            playerName = newName.Substring(0, System.Math.Min(newName.Length, 16));
    }

    [Command]
    public void CmdChooseTeam(int team) => SuecaGameManager.Instance.ChooseTeam(this, team);

    // Só o anfitrião pode começar ou voltar à sala
    [Command]
    public void CmdStartGame()
    {
        if (connectionToClient == NetworkServer.localConnection)
            SuecaGameManager.Instance.StartGame();
    }

    [Command]
    public void CmdReturnToLobby()
    {
        if (connectionToClient == NetworkServer.localConnection)
            SuecaGameManager.Instance.ReturnToLobby();
    }

    [Command]
    public void CmdPlayCard(int cardIndex)
    {
        SuecaGameManager.Instance.PlayCard(this, cardIndex);
    }
}