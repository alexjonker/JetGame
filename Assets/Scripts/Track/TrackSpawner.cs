using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.SceneManagement;

// Add to every track scene via the TrackSetup prefab.
// Spawns the player's jet, aims the camera at it and respawns it after a crash.
public class TrackSpawner : MonoBehaviour
{
    private const float SpawnSpacing = 30f;

    [SerializeField] private JetController jetPrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private ChaseCamera chaseCamera;

    // Awake, not Start: clients must know the prefab before they report the scene loaded and the host spawns.
    // No unsubscribe needed: leaving destroys the NetworkManager before this scene unloads.
    private void Awake()
    {
        NetworkManager net = NetworkManager.Singleton;
        if (net == null || !net.IsListening)
        {
            Debug.LogWarning("No online session: start races from the main menu lobby.");
            return;
        }

        net.AddNetworkPrefab(jetPrefab.gameObject);
        if (net.IsServer)
        {
            net.SceneManager.OnLoadEventCompleted += SpawnJets;
        }
    }

    // Host: one jet per player once everyone loaded the track. Each owner adopts its own in NetJet.OnNetworkSpawn.
    private void SpawnJets(string sceneName, LoadSceneMode mode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        foreach (ulong clientId in clientsCompleted)
        {
            Instantiate(jetPrefab).GetComponent<NetworkObject>().SpawnAsPlayerObject(clientId);
        }
    }

    // Called for the local player's jet, once it spawns on the network.
    public void Adopt(JetController jet)
    {
        jet.GetComponent<JetDeath>().Died += Respawn;
        Respawn(jet);
    }

    private void Respawn(JetController jet)
    {
        // Line players up side by side so they don't spawn inside each other.
        ulong slot = jet.GetComponent<NetworkObject>().OwnerClientId % NetSession.MaxPlayers;
        Vector3 position = spawnPoint.position + spawnPoint.right * (SpawnSpacing * slot);
        jet.Place(position, spawnPoint.rotation);
        jet.GetComponent<NetworkTransform>().Teleport(position, spawnPoint.rotation, jet.transform.localScale);
        chaseCamera.Target = jet.transform;
        chaseCamera.Snap();
    }
}
