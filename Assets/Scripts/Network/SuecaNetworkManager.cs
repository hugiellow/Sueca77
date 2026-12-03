using Mirror;
using UnityEngine;

public class SuecaNetworkManager : NetworkManager
{
    public override void OnServerAddPlayer(NetworkConnectionToClient conn)
    {
        if (playerPrefab == null)
        {
            Debug.LogError("Não foi definido o Player Prefab!");
            return;
        }

        GameObject player = Instantiate(playerPrefab);

        NetworkServer.AddPlayerForConnection(conn, player);

        SuecaGameManager gameManager =
            FindFirstObjectByType<SuecaGameManager>();

        if (gameManager != null)
        {
            SuecaNetworkPlayer networkPlayer =
                player.GetComponent<SuecaNetworkPlayer>();

            if (networkPlayer != null)
                gameManager.RegisterPlayer(networkPlayer);
        }
    }

    public override void OnServerDisconnect(NetworkConnectionToClient conn)
    {
        SuecaGameManager gameManager =
            FindFirstObjectByType<SuecaGameManager>();

        if (gameManager != null)
        {
            SuecaNetworkPlayer player =
                conn.identity != null
                ? conn.identity.GetComponent<SuecaNetworkPlayer>()
                : null;

            if (player != null)
                gameManager.UnregisterPlayer(player);
        }

        base.OnServerDisconnect(conn);
    }
}