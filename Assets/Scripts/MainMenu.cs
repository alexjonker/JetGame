using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Drives the main menu: remembers the player's name and runs the online lobby.
/// </summary>
public class MainMenu : MonoBehaviour
{
    private const string PlayerNameKey = "PlayerName";

    [SerializeField] private string gameSceneName = "TestTrack";

    [Header("Main panel")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private InputField nameField;
    [SerializeField] private Button hostButton;
    [SerializeField] private InputField joinCodeField;
    [SerializeField] private Button joinButton;

    [Header("Lobby panel")]
    [SerializeField] private GameObject lobbyPanel;
    [SerializeField] private Text lobbyCodeText;
    [SerializeField] private Button copyCodeButton;
    [SerializeField] private Text playersText;
    [SerializeField] private Button startButton;
    [SerializeField] private Text waitingText;
    [SerializeField] private Button leaveButton;

    [SerializeField] private Text statusText;

    private bool busy;

    private bool HasJoinCode => !string.IsNullOrWhiteSpace(joinCodeField.text);

    private void Awake()
    {
        nameField.text = PlayerPrefs.GetString(PlayerNameKey, string.Empty);
        joinCodeField.onSubmit.AddListener(_ => Join());
        joinCodeField.onValidateInput = (_, _, c) => char.ToUpperInvariant(c); // lobby codes are upper case
        hostButton.onClick.AddListener(() => Run(() => NetSession.HostAsync(SaveName())));
        joinButton.onClick.AddListener(Join);
        copyCodeButton.onClick.AddListener(() => GUIUtility.systemCopyBuffer = NetSession.Session?.Code);
        startButton.onClick.AddListener(() => Run(() => NetSession.StartRaceAsync(gameSceneName)));
        leaveButton.onClick.AddListener(NetSession.Leave);
    }

    // Lobby state changes arrive from the Sessions SDK at any time, so just mirror it every frame.
    private void Update()
    {
        var session = NetSession.Session;
        mainPanel.SetActive(session == null);
        lobbyPanel.SetActive(session != null);

        hostButton.interactable = !busy;
        joinButton.interactable = !busy && HasJoinCode;
        if (session == null)
        {
            return;
        }

        lobbyCodeText.text = session.Code;
        playersText.text = string.Join("\n", session.Players.Select(NetSession.NameOf))
            + $"\n<color=#8FA3C2>{session.PlayerCount}/{NetSession.MaxPlayers} pilots</color>";
        startButton.gameObject.SetActive(session.IsHost);
        startButton.interactable = !busy;
        waitingText.gameObject.SetActive(!session.IsHost);
    }

    private void Join()
    {
        if (HasJoinCode)
        {
            Run(() => NetSession.JoinAsync(joinCodeField.text, SaveName()));
        }
    }

    private async void Run(Func<Task> action)
    {
        busy = true;
        statusText.text = string.Empty;
        try
        {
            await action();
        }
        catch (Exception e)
        {
            // Bad code, full or locked lobby, no internet, Relay/Lobby not enabled in the dashboard...
            Debug.LogException(e);
            if (statusText != null) // the menu may be gone by now
            {
                statusText.text = e.Message;
            }

            NetSession.Leave();
        }
        finally
        {
            busy = false;
        }
    }

    private string SaveName()
    {
        string enteredName = nameField.text.Trim();
        string playerName = string.IsNullOrEmpty(enteredName) ? NetSession.DefaultPlayerName : enteredName;
        PlayerPrefs.SetString(PlayerNameKey, playerName);
        PlayerPrefs.Save();
        return playerName;
    }
}
