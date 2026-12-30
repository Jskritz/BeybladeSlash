using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

// Hosts or joins a two player game through a join code, and ends it when either side is gone.
// Lives for as long as the game runs, across scene loads.
public class OnlineSession : MonoBehaviour
{
    private const int Players = 2;

    private ISession session;
    private NetworkManager network;

    public bool IsBusy { get; private set; }  // connecting or leaving
    public bool IsOnline => network != null;
    public string JoinCode => session != null && session.IsHost ? session.Code : null;
    public string Status { get; private set; } = "";

    public event Action Changed;

    public Task Host() => Connect("Creating a game...", "Could not create a game. Check your connection.", async () =>
    {
        var options = new SessionOptions { MaxPlayers = Players }.WithRelayNetwork();
        session = await MultiplayerService.Instance.CreateSessionAsync(options);
    });

    public Task Join(string code) => Connect("Joining...", "Could not join. Check the code and your connection.", async () =>
    {
        session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code.Trim().ToUpperInvariant());
    });

    private async Task Connect(string status, string failure, Func<Task> open)
    {
        if (IsBusy || IsOnline)
            return;

        SetState(true, status);
        try
        {
            await SignIn();
            CreateNetworkManager();
            await open();
            SetState(false, "");
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            await Close();
            SetState(false, failure);
        }
    }

    private static async Task SignIn()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            var options = new InitializationOptions();

            // Two copies on one computer need separate profiles to count as two players
            string[] args = Environment.GetCommandLineArgs();
            int flag = Array.IndexOf(args, "-profile");
            if (flag >= 0 && flag + 1 < args.Length)
                options.SetProfile(args[flag + 1]);

            await UnityServices.InitializeAsync(options);
        }

        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    // The session starts and stops the network itself, but needs a manager to do it with
    private void CreateNetworkManager()
    {
        // Neither player's game may stop when its window loses focus
        Application.runInBackground = true;

        var holder = new GameObject("NetworkManager");
        DontDestroyOnLoad(holder);
        var transport = holder.AddComponent<UnityTransport>();
#if UNITY_WEBGL
        // A browser reaches the relay over a secure web socket, which the session asks for by itself
        transport.UseWebSockets = true;
#endif
        network = holder.AddComponent<NetworkManager>();
        network.NetworkConfig = new NetworkConfig { NetworkTransport = transport };
        network.OnClientDisconnectCallback += OnDisconnected;
    }

    // Ends the game and loads a fresh scene to wait in
    private async void OnDisconnected(ulong clientId)
    {
        if (IsBusy || !IsOnline)
            return;

        string reason = network.IsServer ? "The other player left." : "Lost the connection to the host.";
        SetState(true, reason);
        await Close();
        SetState(false, reason);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private async Task Close()
    {
        if (network != null)
            network.OnClientDisconnectCallback -= OnDisconnected;

        if (session != null)
        {
            try
            {
                if (session.IsHost)
                    await session.AsHost().DeleteAsync();
                else
                    await session.LeaveAsync();
            }
            catch (Exception error)
            {
                // The other side may have closed it already
                Debug.LogWarning("Leaving the session: " + error.Message);
            }
            session = null;
        }

        if (network != null)
        {
            network.Shutdown();
            while (network.ShutdownInProgress)
                await Task.Yield();
            Destroy(network.gameObject);
            network = null;
        }
    }

    private void SetState(bool busy, string status)
    {
        IsBusy = busy;
        Status = status;
        Changed?.Invoke();
    }
}
