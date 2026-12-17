
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class SnakeMovement : MonoBehaviour
{
    [Header("Snake Parts")]
    [SerializeField] private Transform[] snakeParts;

    [Header("Movement Settings")]
    [SerializeField, Min(0.01f)] private float speed = 2f;
    [SerializeField, Min(0.01f)] private float stepDistance = 1f;
    [SerializeField, Min(0f)] private float stepDelay = 0.3f;

    [Header("Waypoint Detection Settings")]
    [SerializeField] private float waypointProximityThreshold = 0.2f;
    [SerializeField] private float headWaypointReachDistance = 0.1f;

    [Header("Waypoint Selection")]
    [SerializeField] private bool useClosestWaypoint = true;
    [SerializeField] private int startingWaypointIndex = 0;
    [SerializeField] private bool reverseWaypointOrder = false;

    [Header("Corner Fix Prefab")]
    [SerializeField] private GameObject cornerFixPrefab;
    [SerializeField] private float cornerRotationOffset = 0f;

    private Rigidbody2D head_rb;

    // Waypoints are controlled exclusively by child GameObjects.
    private readonly List<Transform> waypointObjects =
        new List<Transform>();

    // Runtime waypoint positions. Never exposed in the Inspector.
    private Vector2[] waypoints;

    private int currentWaypointIndex;

    private Vector2[] oldPositions;
    private Vector2[] targetPositions;

    private WaitForSeconds stepWait;

    private Dictionary<int, GameObject> activeCornerFixes =
        new Dictionary<int, GameObject>();

    // Reused every physics step so corner-fix updates allocate no garbage.
    private readonly List<int> cornersToRemoveBuffer = new List<int>();

    // ==========================================
    // LEVEL PATH SETUP
    // ==========================================

    public void SetLevelPath(Vector2Int[] path, float newSpeed)
    {
        if (path == null || path.Length == 0)
        {
            Debug.LogError("Level path is empty!");
            return;
        }

        StopAllCoroutines();

        ClearCornerFixes();

        speed = Mathf.Max(0.01f, newSpeed);
        useClosestWaypoint = true;

        List<Transform> existingWaypoints = FindWaypointChildren();

        foreach (Transform waypoint in existingWaypoints)
        {
            if (waypoint != null)
                Destroy(waypoint.gameObject);
        }

        // Create waypoint GameObjects from the supplied path.
        for (int i = 0; i < path.Length; i++)
        {
            GameObject waypoint =
                new GameObject("Waypoint_" + i);

            waypoint.transform.SetParent(transform, false);

            waypoint.transform.position = new Vector3(
                path[i].x,
                path[i].y,
                transform.position.z
            );
        }

        InitializeSnake();
    }

    // ==========================================
    // INITIALIZATION
    // ==========================================

    private void Start()
    {
        InitializeSnake();
    }

    private void InitializeSnake()
    {
        waypointObjects.Clear();

        waypointObjects.AddRange(FindWaypointChildren());

        if (reverseWaypointOrder)
            waypointObjects.Reverse();

        if (waypointObjects.Count == 0)
        {
            Debug.LogError(
                "No waypoint GameObjects found! " +
                "Create children named Waypoint_0, Waypoint_1, etc."
            );

            enabled = false;
            return;
        }

        // Read positions directly from waypoint GameObjects.
        waypoints = new Vector2[waypointObjects.Count];

        for (int i = 0; i < waypointObjects.Count; i++)
        {
            waypoints[i] = waypointObjects[i].position;
        }

        // Find snake body parts.
        List<Transform> validParts = new List<Transform>();

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);

            if (child.CompareTag("Snake"))
                validParts.Add(child);
        }

        snakeParts = validParts.ToArray();

        if (snakeParts.Length == 0)
        {
            Debug.LogError(
                "Snake has no body parts tagged Snake!"
            );

            enabled = false;
            return;
        }

        head_rb = snakeParts[0].GetComponent<Rigidbody2D>();

        if (head_rb == null)
        {
            Debug.LogError(
                "Snake head needs a Rigidbody2D!"
            );

            enabled = false;
            return;
        }

        oldPositions = new Vector2[snakeParts.Length];
        targetPositions = new Vector2[snakeParts.Length];

        stepWait = new WaitForSeconds(stepDelay);

        // Select starting waypoint.
        if (useClosestWaypoint)
        {
            currentWaypointIndex = FindNextWaypointIndex(head_rb.position);
        }
        else
        {
            currentWaypointIndex = Mathf.Clamp(
                startingWaypointIndex,
                0,
                waypoints.Length - 1
            );
        }

        // Spawn fixes for corners occupied by the body,
        // except when the tail itself occupies the corner.
        for (int w = 0; w < waypoints.Length; w++)
        {
            Vector2 waypointPosition = waypoints[w];

            for (int i = 0; i < snakeParts.Length - 1; i++)
            {
                float distance = DistanceFromPointToSegment(
                    waypointPosition,
                    snakeParts[i].position,
                    snakeParts[i + 1].position
                );

                if (distance <= waypointProximityThreshold)
                {
                    ActivateCornerFix(w);
                    break;
                }
            }
        }

        Vector2 initialDirection =
            (waypoints[currentWaypointIndex] -
            head_rb.position).normalized;

        if (initialDirection != Vector2.zero)
            RotatePart(snakeParts[0], initialDirection);

        RotateTail();

        StartCoroutine(SnakeMovementLoop());
    }

    /// <summary>
    /// Picks the next waypoint along the configured route direction. Choosing
    /// the next endpoint of the nearest path segment makes a reversed snake
    /// start along the same route in the opposite direction, even when its
    /// head is between waypoints.
    /// </summary>
    private int FindNextWaypointIndex(Vector2 headPosition)
    {
        int closestWaypointIndex = 0;
        float closestWaypointDistance = float.MaxValue;

        for (int i = 0; i < waypoints.Length; i++)
        {
            float distance = Vector2.Distance(headPosition, waypoints[i]);
            if (distance < closestWaypointDistance)
            {
                closestWaypointDistance = distance;
                closestWaypointIndex = i;
            }
        }

        // If already at a waypoint, continue to the next point in route order.
        if (closestWaypointDistance <= headWaypointReachDistance)
            return (closestWaypointIndex + 1) % waypoints.Length;

        int nextWaypointIndex = 1 % waypoints.Length;
        float closestSegmentDistance = float.MaxValue;

        for (int i = 0; i < waypoints.Length; i++)
        {
            int nextIndex = (i + 1) % waypoints.Length;
            float distance = DistanceFromPointToSegment(
                headPosition,
                waypoints[i],
                waypoints[nextIndex]
            );

            if (distance < closestSegmentDistance)
            {
                closestSegmentDistance = distance;
                nextWaypointIndex = nextIndex;
            }
        }

        return nextWaypointIndex;
    }

    // ==========================================
    // WAYPOINT DETECTION
    // ==========================================

    private List<Transform> FindWaypointChildren()
    {
        List<Transform> result = new List<Transform>();

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);

            if (child.name.StartsWith(
                "Waypoint_",
                System.StringComparison.Ordinal
            ))
            {
                result.Add(child);
            }
        }

        result.Sort((a, b) =>
            ExtractWaypointIndex(a.name).CompareTo(
                ExtractWaypointIndex(b.name)
            )
        );

        return result;
    }

    private static int ExtractWaypointIndex(string name)
    {
        int separator = name.LastIndexOf('_');

        return separator >= 0 &&
            int.TryParse(
                name.Substring(separator + 1),
                out int index
            )
            ? index
            : int.MaxValue;
    }

    // Show the ordered path in the Scene view while editing the level.
    private void OnDrawGizmos()
    {
        List<Transform> editorWaypoints = FindWaypointChildren();
        if (editorWaypoints.Count < 2)
            return;

        Gizmos.color = Color.cyan;
        for (int i = 0; i < editorWaypoints.Count; i++)
        {
            Transform current = editorWaypoints[i];
            Transform next = editorWaypoints[(i + 1) % editorWaypoints.Count];
            if (current != null && next != null)
                Gizmos.DrawLine(current.position, next.position);
        }
    }

    // ==========================================
    // MOVEMENT LOOP
    // ==========================================

    private IEnumerator SnakeMovementLoop()
    {
        while (true)
        {
            if (!GameManager.isAlive)
                yield break;

            yield return StartCoroutine(MoveSnakeStep());

            yield return stepWait;
        }
    }

    public void StopMovement()
    {
        StopAllCoroutines();

        if (head_rb != null)
        {
            head_rb.linearVelocity = Vector2.zero;
            head_rb.angularVelocity = 0f;

            head_rb.constraints =
                RigidbodyConstraints2D.FreezeAll;
        }
    }

    private IEnumerator MoveSnakeStep()
    {
        if (GameManager.isInMenu)
            yield break;

        Vector2 headPosition = head_rb.position;

        if (Vector2.Distance(
            headPosition,
            waypoints[currentWaypointIndex]
        ) <= headWaypointReachDistance)
        {
            ActivateCornerFix(currentWaypointIndex);

            currentWaypointIndex =
                (currentWaypointIndex + 1) % waypoints.Length;
        }

        Vector2 targetWaypoint =
            waypoints[currentWaypointIndex];

        Vector2 direction =
            (targetWaypoint - headPosition).normalized;

        if (direction == Vector2.zero)
            yield break;

        float distance =
            Vector2.Distance(headPosition, targetWaypoint);

        float moveDistance =
            Mathf.Min(stepDistance, distance);

        Vector2 nextHeadPosition =
            headPosition + direction * moveDistance;

        RotatePart(snakeParts[0], direction);

        for (int i = 0; i < snakeParts.Length; i++)
            oldPositions[i] = snakeParts[i].position;

        targetPositions[0] = nextHeadPosition;

        for (int i = 1; i < snakeParts.Length; i++)
            targetPositions[i] = oldPositions[i - 1];

        bool finished = false;

        while (!finished)
        {
            if (!GameManager.isAlive)
                yield break;

            finished = true;

            int tailIndex = snakeParts.Length - 1;
            Vector2 oldTailPosition = snakeParts[tailIndex].position;

            Vector2 headNext = Vector2.MoveTowards(
                head_rb.position,
                targetPositions[0],
                speed * Time.fixedDeltaTime
            );

            head_rb.MovePosition(headNext);

            if (Vector2.Distance(head_rb.position, targetPositions[0]) > 0.01f)
                finished = false;

            for (int i = 1; i < snakeParts.Length; i++)
            {
                snakeParts[i].position = Vector2.MoveTowards(
                    snakeParts[i].position,
                    targetPositions[i],
                    speed * Time.fixedDeltaTime
                );

                if (Vector2.Distance(snakeParts[i].position, targetPositions[i]) > 0.01f)
                    finished = false;
            }

            UpdateCornerFixes(oldTailPosition, snakeParts[tailIndex].position);
            RotateTail();

            yield return new WaitForFixedUpdate();
        }

        head_rb.position = targetPositions[0];
        for (int i = 1; i < snakeParts.Length; i++)
            snakeParts[i].position = targetPositions[i];

        int finalTailIndex = snakeParts.Length - 1;
        UpdateCornerFixes(
            snakeParts[finalTailIndex].position,
            snakeParts[finalTailIndex].position
        );
        RotateTail();
    }

    // ==========================================
    // CORNER FIX SYSTEM
    // ==========================================

    private void ActivateCornerFix(int waypointIndex)
    {
        if (waypoints.Length < 3)
            return;

        if (activeCornerFixes.ContainsKey(waypointIndex))
            return;

        // Tail already occupies this corner: no fix needed.
        int tailIndex = snakeParts.Length - 1;

        if (Vector2.Distance(
            snakeParts[tailIndex].position,
            waypoints[waypointIndex]
        ) <= waypointProximityThreshold)
        {
            return;
        }

        int previousIndex =
            (waypointIndex - 1 + waypoints.Length) %
            waypoints.Length;

        int nextIndex =
            (waypointIndex + 1) % waypoints.Length;

        Vector2 incomingDirection =
            (waypoints[waypointIndex] -
            waypoints[previousIndex]).normalized;

        Vector2 outgoingDirection =
            (waypoints[nextIndex] -
            waypoints[waypointIndex]).normalized;

        if (incomingDirection == Vector2.zero ||
            outgoingDirection == Vector2.zero)
            return;

        float cross =
            incomingDirection.x * outgoingDirection.y -
            incomingDirection.y * outgoingDirection.x;

        if (Mathf.Abs(cross) < 0.001f)
            return;

        if (cornerFixPrefab == null)
        {
            Debug.LogWarning(
                "Corner Fix Prefab has not been assigned!"
            );

            return;
        }

        float angle =
            Mathf.Atan2(
                incomingDirection.y,
                incomingDirection.x
            ) * Mathf.Rad2Deg;

        angle += cornerRotationOffset;

        Quaternion rotation =
            Quaternion.Euler(0f, 0f, angle);

        Vector3 spawnPosition = new Vector3(
            waypoints[waypointIndex].x,
            waypoints[waypointIndex].y,
            transform.position.z
        );

        GameObject corner = Instantiate(
            cornerFixPrefab,
            spawnPosition,
            rotation,
            transform
        );

        corner.tag = "Untagged";

        activeCornerFixes.Add(
            waypointIndex,
            corner
        );
    }

    private void UpdateCornerFixes(
        Vector2 oldTailPosition,
        Vector2 newTailPosition
    )
    {
        if (activeCornerFixes.Count == 0)
            return;

        cornersToRemoveBuffer.Clear();

        foreach (KeyValuePair<int, GameObject> entry
            in activeCornerFixes)
        {
            int waypointIndex = entry.Key;

            float distance = DistanceFromPointToSegment(
                waypoints[waypointIndex],
                oldTailPosition,
                newTailPosition
            );

            // Remove the fix as soon as the tail reaches the corner.
            if (distance <= waypointProximityThreshold ||
                Vector2.Distance(
                    newTailPosition,
                    waypoints[waypointIndex]
                ) <= waypointProximityThreshold)
            {
                cornersToRemoveBuffer.Add(waypointIndex);
            }
        }

        foreach (int waypointIndex in cornersToRemoveBuffer)
        {
            if (activeCornerFixes[waypointIndex] != null)
            {
                Destroy(activeCornerFixes[waypointIndex]);
            }

            activeCornerFixes.Remove(waypointIndex);
        }
    }

    private float DistanceFromPointToSegment(
        Vector2 point,
        Vector2 segmentStart,
        Vector2 segmentEnd
    )
    {
        Vector2 segment = segmentEnd - segmentStart;

        float lengthSquared = segment.sqrMagnitude;

        if (lengthSquared < 0.0001f)
            return Vector2.Distance(point, segmentStart);

        float t = Mathf.Clamp01(
            Vector2.Dot(point - segmentStart, segment) /
            lengthSquared
        );

        Vector2 closestPoint =
            segmentStart + t * segment;

        return Vector2.Distance(point, closestPoint);
    }

    // ==========================================
    // ROTATION SYSTEM
    // ==========================================

    private void RotatePart(Transform part, Vector2 direction)
    {
        if (direction == Vector2.zero)
            return;

        float angle =
            Mathf.Atan2(direction.y, direction.x) *
            Mathf.Rad2Deg - 90f;

        part.rotation = Quaternion.Euler(
            0f,
            0f,
            angle
        );
    }

    private void RotateTail()
    {
        if (snakeParts.Length < 2)
            return;

        int tailIndex = snakeParts.Length - 1;
        int previousIndex = tailIndex - 1;

        Vector2 tailDirection = (
            snakeParts[previousIndex].position -
            snakeParts[tailIndex].position
        ).normalized;

        RotatePart(
            snakeParts[tailIndex],
            tailDirection
        );
    }

    // ==========================================
    // CLEANUP
    // ==========================================

    private void ClearCornerFixes()
    {
        foreach (GameObject corner in activeCornerFixes.Values)
        {
            if (corner != null)
                Destroy(corner);
        }

        activeCornerFixes.Clear();
    }

    private void OnDestroy()
    {
        ClearCornerFixes();
    }
}
