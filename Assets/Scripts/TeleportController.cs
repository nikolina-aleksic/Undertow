using System.Collections.Generic;
using UnityEngine;

public class TeleportController : MonoBehaviour
{
    // Every enabled teleport registers itself here so ActivateAll() can reach all of them
    private static readonly List<TeleportController> allTeleports = new List<TeleportController>();

    [Header("Destination")]
    [Tooltip("Default destination, can be overridden by TeleportManager")]
    [SerializeField] private Transform destination;

    [Header("Options")]
    [SerializeField] private bool startActive = false;
    [SerializeField] private bool copyDestinationRotation = true;

    [Header("Player")]
    [SerializeField] private string playerTag = "Player";

    private bool isTeleportActive;
    private Transform currentDestination;

    private void Awake()
    {
        isTeleportActive = startActive;
        currentDestination = destination;
    }

    private void OnEnable()
    {
        allTeleports.Add(this);
    }

    private void OnDisable()
    {
        allTeleports.Remove(this);
    }

    public void ActivateTeleport() { isTeleportActive = true; }
    public void DeactivateTeleport() { isTeleportActive = false; }

    // Activates every teleport in the scene
    public static void ActivateAll()
    {
        foreach (TeleportController teleport in allTeleports)
        {
            if (teleport != null) teleport.isTeleportActive = true;
        }
    }

    public void ActivateAllTeleports()
    {
        ActivateAll();
    }

    // Called by TeleportManager to change where this teleport leads
    public void SetDestination(Transform newDestination)
    {
        if (newDestination != null) currentDestination = newDestination;
    }

    // for TriggerController
    public void Teleport()
    {
        if (!isTeleportActive || currentDestination == null) return;

        Debug.Log($"Teleport: {gameObject.name} -> {currentDestination.name}", this);

        GameObject taggedPlayer = GameObject.FindGameObjectWithTag(playerTag);
        if (taggedPlayer == null) return;

        // If the tag is on a child object, move the root that holds the CharacterController
        CharacterController cc = taggedPlayer.GetComponentInParent<CharacterController>();
        Transform playerRoot = cc != null ? cc.transform : taggedPlayer.transform;

        // The CharacterController must be disabled while changing the position,
        // otherwise it snaps the player back to the old position
        if (cc != null) cc.enabled = false;

        playerRoot.position = currentDestination.position;

        if (copyDestinationRotation)
        {
            playerRoot.rotation = currentDestination.rotation;
        }

        // Make the physics engine aware of the new position immediately
        Physics.SyncTransforms();

        if (cc != null) cc.enabled = true;
    }
}