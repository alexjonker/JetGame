using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

// Online play through Unity Lobby + Relay: no own server needed.
// Players gather in a lobby by join code; when the host starts the race the lobby locks,
// Relay starts (clients connect on their own) and the host moves everyone to the track.
public static class NetSession
{
    public const int MaxPlayers = 8;
    public const string DefaultPlayerName = "Pilot";
    private const string NameKey = "name";
    private const string MenuScene = "MainMenu";
    private const float ConnectTimeout = 10f;

    // The lobby we are in, or null when not in one.
    public static ISession Session { get; private set; }

    private static bool leaving; // Leave() triggers OnClientStopped/RemovedFromSession, which call it again

    public static async Task HostAsync(string playerName)
    {
        await SignInAsync();
        var options = new SessionOptions { MaxPlayers = MaxPlayers };
        options.PlayerProperties[NameKey] = new PlayerProperty(playerName);
        Enter(await MultiplayerService.Instance.CreateSessionAsync(options));
    }

    public static async Task JoinAsync(string code, string playerName)
    {
        await SignInAsync();
        var options = new JoinSessionOptions();
        options.PlayerProperties[NameKey] = new PlayerProperty(playerName);
        Enter(await MultiplayerService.Instance.JoinSessionByCodeAsync(code.Trim(), options));
    }

    public static string NameOf(IReadOnlyPlayer player) =>
        player.Properties.TryGetValue(NameKey, out PlayerProperty name) ? name.Value : DefaultPlayerName;

    // Host only: lock the lobby, start Relay, wait for everyone to connect, then load the track for all.
    public static async Task StartRaceAsync(string trackScene)
    {
        IHostSession host = Session.AsHost();
        host.IsLocked = true;
        await host.SavePropertiesAsync();
        await host.Network.StartRelayNetworkAsync(new RelayNetworkOptions());

        // shortcut: anyone not connected within the timeout spectates without a jet; add late spawning if that shows up.
        float deadline = Time.realtimeSinceStartup + ConnectTimeout;
        while (NetworkManager.Singleton.ConnectedClientsIds.Count < Session.PlayerCount && Time.realtimeSinceStartup < deadline)
        {
            await Task.Delay(100);
        }

        NetworkManager.Singleton.SceneManager.LoadScene(trackScene, LoadSceneMode.Single);
    }

    // Leaves the lobby and the race (if any) and returns to the menu.
    public static void Leave()
    {
        if (leaving)
        {
            return;
        }

        leaving = true;
        if (Session != null)
        {
            Session.LeaveAsync(); // fire-and-forget; the host leaving deletes the lobby
            Session = null;
        }

        if (NetworkManager.Singleton != null)
        {
            Object.Destroy(NetworkManager.Singleton.gameObject); // shuts the connection down
        }

        if (SceneManager.GetActiveScene().name != MenuScene)
        {
            SceneManager.LoadScene(MenuScene);
        }
    }

    private static async Task SignInAsync()
    {
        await UnityServices.InitializeAsync(); // returns at once when already initialized
        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    private static void Enter(ISession session)
    {
        Session = session;
        leaving = false;
        session.RemovedFromSession += Leave; // kicked, or the host left
        session.Deleted += Leave;

        // Must exist before the host starts Relay: the Sessions SDK starts NGO host/client on it by itself.
        var managerObject = new GameObject("NetworkManager");
        var transport = managerObject.AddComponent<UnityTransport>();
        var manager = managerObject.AddComponent<NetworkManager>();
        // AddComponent at runtime leaves NetworkConfig null (only the inspector creates it).
        manager.NetworkConfig = new NetworkConfig
        {
            NetworkTransport = transport,
            ForceSamePrefabs = false, // TrackSpawner registers the jet prefab once the track loads
        };
        // Fires on kicks, the host quitting and connection loss alike.
        manager.OnClientStopped += _ => Leave();
    }
}
