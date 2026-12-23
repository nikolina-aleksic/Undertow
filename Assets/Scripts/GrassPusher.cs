using UnityEngine;

/// <summary>
/// Tells the grass shader where the player is,
/// plus a "trail" point that lags behind, so grass springs back slowly like underwater.
/// </summary>

[RequireComponent(typeof(CharacterController))]
public class GrassPusher : MonoBehaviour
{
    [SerializeField] private float radius = 2f;              // How far from the player the grass reacts
    [SerializeField] private float returnTime = 0.6f;        // Higher = grass returns more slowly
    [SerializeField] private float maxTrailLength = 4f;
    [SerializeField] private float teleportDistance = 3f;    // A bigger jump in one frame counts as a teleport

    private static readonly int PlayerPosId = Shader.PropertyToID("_GrassPlayerPos");
    private static readonly int PlayerTrailId = Shader.PropertyToID("_GrassPlayerTrail");

    private CharacterController controller;
    private Vector3 lastFeet;
    private Vector3 trail;
    private Vector3 trailVelocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void OnEnable()
    {
        ResetTrail(GetFeetPosition());
    }

    private void LateUpdate()
    {
        Vector3 feet = GetFeetPosition();

        if (Vector3.Distance(feet, lastFeet) > teleportDistance)
        {
            ResetTrail(feet); // Don't drag the trail through the whole level
        }

        trail = Vector3.SmoothDamp(trail, feet, ref trailVelocity, returnTime);
        trail = feet + Vector3.ClampMagnitude(trail - feet, maxTrailLength);
        lastFeet = feet;

        Shader.SetGlobalVector(PlayerPosId, new Vector4(feet.x, feet.y, feet.z, radius));
        Shader.SetGlobalVector(PlayerTrailId, trail);
    }

    private void OnDisable()
    {
        Shader.SetGlobalVector(PlayerPosId, Vector4.zero); // Radius 0 turns the push off
    }

    private void ResetTrail(Vector3 feet)
    {
        lastFeet = feet;
        trail = feet;
        trailVelocity = Vector3.zero;
    }

    private Vector3 GetFeetPosition()
    {
        Vector3 position = transform.position;
        position.y = controller.bounds.min.y;
        return position;
    }
}