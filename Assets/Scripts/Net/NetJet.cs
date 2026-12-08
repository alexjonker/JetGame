using Unity.Netcode;
using UnityEngine;

// Network glue for a jet: the owner flies it and shares its controls, everyone else just watches.
// Position comes from the owner-authoritative NetworkTransform; NetworkRigidbody makes remote copies kinematic.
[RequireComponent(typeof(JetController))]
public class NetJet : NetworkBehaviour
{
    private readonly NetworkVariable<JetControls> controls = new(writePerm: NetworkVariableWritePermission.Owner);
    private JetController jet;

    private void Awake()
    {
        jet = GetComponent<JetController>();
    }

    public override void OnNetworkSpawn()
    {
        GetComponent<PlayerJetInput>().enabled = IsOwner;
        GetComponent<JetDebugHud>().enabled = IsOwner;

        if (IsOwner)
        {
            FindAnyObjectByType<TrackSpawner>().Adopt(jet);
        }
    }

    private void Update()
    {
        if (!IsSpawned)
        {
            return;
        }

        // Remote copies get the controls so their control surfaces and nozzle animate.
        if (IsOwner)
        {
            controls.Value = jet.Controls;
        }
        else
        {
            jet.Controls = controls.Value;
        }
    }
}
