using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

// Kills the jet: explodes and hides it on every client, then raises Died on the owner so it can respawn.
// Any cause of death (crash, weapons, out of bounds...) just calls Die() on the owner's copy.
[RequireComponent(typeof(JetController))]
public class JetDeath : NetworkBehaviour
{
    [SerializeField] private ParticleSystem explosionPrefab; // destroys itself when done
    [SerializeField] private float respawnDelay = 3f;

    private JetController jet;
    private Rigidbody body;
    private Renderer[] renderers;
    private Collider[] colliders;

    public event Action<JetController> Died;
    private bool dead;

    private void Awake()
    {
        jet = GetComponent<JetController>();
        body = GetComponent<Rigidbody>();
        renderers = GetComponentsInChildren<Renderer>();
        colliders = GetComponentsInChildren<Collider>();
        jet.Crashed += _ => Die();
    }

    public void Die()
    {
        if (IsOwner && !dead)
        {
            ExplodeRpc(transform.position);
        }
    }

    [Rpc(SendTo.Everyone)]
    private void ExplodeRpc(Vector3 position)
    {
        StartCoroutine(Explode(position));
    }

    private IEnumerator Explode(Vector3 position)
    {
        Instantiate(explosionPrefab, position, Quaternion.identity);
        SetAlive(false);
        yield return new WaitForSeconds(respawnDelay);
        SetAlive(true);
        if (IsOwner)
        {
            Died?.Invoke(jet);
        }
    }

    private void SetAlive(bool alive)
    {
        dead = !alive;
        foreach (Renderer r in renderers) r.enabled = alive;
        foreach (Collider c in colliders) c.enabled = alive;

        // The owner simulates the jet: freeze the wreck where it died so the chase camera watches the blast.
        if (IsOwner)
        {
            body.isKinematic = !alive;
            jet.enabled = alive;
        }
    }
}
