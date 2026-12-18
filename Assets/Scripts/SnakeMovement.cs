using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Moves a snake along a closed waypoint path.
///
/// The head advances a single arc-length position along the path, and every
/// body part is placed at a fixed arc-length offset behind the head. Because
/// parts are driven by path distance (not by "follow the previous part"),
/// consecutive parts always sit exactly <see cref="spacing"/> apart, so the
/// snake reads as one continuous body with no gaps.
///
/// All transforms are written in world space, so the snake behaves correctly
/// no matter how the parent or individual parts are rotated or scaled, and no
/// matter what order the parts appear in the hierarchy.
/// </summary>
public class SnakeMovement : MonoBehaviour
{
    [Header("Snake Parts")]
    [Tooltip("Optional explicit ordering from head to tail. Leave empty to detect automatically.")]
    [SerializeField] private Transform[] snakeParts;

    [Header("Movement Settings")]
    [Tooltip("Units per second the snake travels along the path.")]
    [SerializeField, Min(0.01f)] private float speed = 2f;

    [Header("Body Settings")]
    [Tooltip("Distance between consecutive part centers. 1 = one grid tile. 0 = auto from sprite size.")]
    [SerializeField, Min(0f)] private float spacing = 1f;

    [Tooltip("Rotate every part to face along the path so the body follows corners.")]
    [SerializeField] private bool rotateParts = true;

    [Tooltip("Extra rotation added to every part. -90 matches the original head art.")]
    [SerializeField] private float rotationOffset = -90f;

    [Header("Waypoint Settings")]
    [Tooltip("Waypoint names must start with this prefix.")]
    [SerializeField] private string waypointPrefix = "Waypoint_";

    [Tooltip("Reverse the waypoint order so the snake travels the path the other way.")]
    [SerializeField] private bool reverseWaypointOrder = false;

    [Header("Corner Fix")]
    [Tooltip("Optional prefab spawned at corners the body is currently covering, to close diagonal gaps.")]
    [SerializeField] private GameObject cornerFixPrefab;
    [SerializeField] private float cornerRotationOffset = 0f;

    // ---- runtime ----

    private Rigidbody2D headRb;

    /// <summary>Parts ordered head first, then body, then tail.</summary>
    private Transform[] orderedParts;

    private readonly List<Transform> waypointObjects = new List<Transform>();

    private Vector2[] waypoints;

    /// <summary>Arc length from waypoint 0 to each waypoint.</summary>
    private float[] waypointArc;

    private float pathLength;

    /// <summary>Current arc-length position of the head along the path.</summary>
    private float headArc;

    private float spacingValue;

    private readonly Dictionary<int, GameObject> activeCornerFixes =
        new Dictionary<int, GameObject>();

    // ==========================================
    // PUBLIC API
    // ==========================================

    /// <summary>
    /// Rebuilds the path from a grid path and restarts the snake.
    /// Kept for compatibility with level setup code.
    /// </summary>
    public void SetLevelPath(Vector2Int[] path, float newSpeed)
    {
        if (path == null || path.Length < 2)
        {
            Debug.LogError("Level path needs at least two points!");
            return;
        }

        StopAllCoroutines();
        ClearCornerFixes();

        speed = Mathf.Max(0.01f, newSpeed);

        // Remove any existing waypoint children.
        foreach (Transform waypoint in FindWaypointChildren())
        {
            if (waypoint != null)
                Destroy(waypoint.gameObject);
        }

        // Recreate waypoints from the supplied path.
        for (int i = 0; i < path.Length; i++)
        {
            GameObject waypoint = new GameObject(waypointPrefix + i);
            waypoint.transform.SetParent(transform, false);
            waypoint.transform.position = new Vector3(
                path[i].x,
                path[i].y,
                transform.position.z
            );
        }

        InitializeSnake();
    }

    /// <summary>Stops all movement and freezes the snake in place.</summary>
    public void StopMovement()
    {
        StopAllCoroutines();

        if (headRb != null)
        {
            headRb.linearVelocity = Vector2.zero;
            headRb.angularVelocity = 0f;
            headRb.constraints = RigidbodyConstraints2D.FreezeAll;
        }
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
        if (!BuildWaypoints())
            return;

        if (!BuildParts())
            return;

        spacingValue = spacing > 0f ? spacing : ComputeSpacing();

        // Start the head at the point on the path nearest its authored position.
        headArc = ClosestArcOnPath(orderedParts[0].position);

        // Snap everything to the path immediately so there is no first-frame pop.
        PlaceParts(true);
        UpdateCornerFixes();

        StartCoroutine(MovementLoop());
    }

    private bool BuildWaypoints()
    {
        waypointObjects.Clear();
        waypointObjects.AddRange(FindWaypointChildren());

        if (reverseWaypointOrder)
            waypointObjects.Reverse();

        if (waypointObjects.Count < 2)
        {
            Debug.LogError("Snake needs at least two waypoints named '" +
                waypointPrefix + "0', '" + waypointPrefix + "1', ...");
            enabled = false;
            return false;
        }

        waypoints = new Vector2[waypointObjects.Count];
        for (int i = 0; i < waypoints.Length; i++)
            waypoints[i] = waypointObjects[i].position;

        BuildArcTable();
        return true;
    }

    private bool BuildParts()
    {
        List<Transform> parts = FindSnakeParts();

        if (parts.Count == 0)
        {
            Debug.LogError("Snake has no body parts tagged 'Snake'!");
            enabled = false;
            return false;
        }

        // Explicit ordering wins if provided.
        if (snakeParts != null && snakeParts.Length >= 2)
        {
            bool valid = true;
            foreach (Transform part in snakeParts)
                if (part == null) { valid = false; break; }

            if (valid)
            {
                orderedParts = snakeParts;
                headRb = orderedParts[0].GetComponent<Rigidbody2D>();
                if (headRb == null)
                {
                    Debug.LogError("Snake head needs a Rigidbody2D!");
                    enabled = false;
                    return false;
                }
                return true;
            }
        }

        Transform head = FindHead(parts);
        if (head == null)
        {
            Debug.LogError("Could not identify the snake head!");
            enabled = false;
            return false;
        }

        orderedParts = OrderPartsAlongPath(parts, head);

        headRb = orderedParts[0].GetComponent<Rigidbody2D>();
        if (headRb == null)
        {
            Debug.LogError("Snake head needs a Rigidbody2D!");
            enabled = false;
            return false;
        }

        return true;
    }

    // ==========================================
    // PART DISCOVERY
    // ==========================================

    private List<Transform> FindSnakeParts()
    {
        List<Transform> parts = new List<Transform>();

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child.CompareTag("Snake"))
                parts.Add(child);
        }

        return parts;
    }

    /// <summary>
    /// Finds the head part. Priority: name contains "Head", then a part with a
    /// child named "Tong" (tongue), then the part whose sprite is unique, then
    /// the first part.
    /// </summary>
    private Transform FindHead(List<Transform> parts)
    {
        // 1) Name based.
        foreach (Transform part in parts)
            if (part.name.ToLowerInvariant().Contains("head"))
                return part;

        // 2) Tongue child.
        foreach (Transform part in parts)
        {
            foreach (Transform child in part)
            {
                if (child.name.ToLowerInvariant().Contains("tong"))
                    return part;
            }
        }

        // 3) Unique sprite that is not the tail.
        Dictionary<Sprite, int> counts = new Dictionary<Sprite, int>();
        foreach (Transform part in parts)
        {
            SpriteRenderer sr = part.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
            {
                counts.TryGetValue(sr.sprite, out int c);
                counts[sr.sprite] = c + 1;
            }
        }

        foreach (Transform part in parts)
        {
            if (part.name.ToLowerInvariant().Contains("tail"))
                continue;

            SpriteRenderer sr = part.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null && counts[sr.sprite] == 1)
                return part;
        }

        // 4) Fallback.
        return parts[0];
    }

    /// <summary>
    /// Orders the parts by their arc distance from the head along the authored
    /// chain direction. Normally the body sits behind the head, but when
    /// <see cref="reverseWaypointOrder"/> flips the path the authored chain can
    /// extend forward instead; picking the direction from the nearest part
    /// keeps the head-to-tail order correct either way. This makes the result
    /// independent of hierarchy order.
    /// </summary>
    private Transform[] OrderPartsAlongPath(List<Transform> parts, Transform head)
    {
        float headA = ClosestArcOnPath(head.position);

        // Find the closest other part and which way along the path it lies.
        // That is the direction the authored chain runs (head -> body -> tail).
        bool chainForward = false;
        float nearestDistance = float.MaxValue;
        foreach (Transform part in parts)
        {
            if (part == head)
                continue;

            float arc = ClosestArcOnPath(part.position);
            float forwardDistance = Mathf.Repeat(arc - headA, pathLength);
            float behindDistance = Mathf.Repeat(headA - arc, pathLength);

            if (forwardDistance < behindDistance)
            {
                if (forwardDistance < nearestDistance)
                {
                    nearestDistance = forwardDistance;
                    chainForward = true;
                }
            }
            else if (behindDistance < nearestDistance)
            {
                nearestDistance = behindDistance;
                chainForward = false;
            }
        }

        List<Transform> rest = new List<Transform>();
        foreach (Transform part in parts)
            if (part != head)
                rest.Add(part);

        rest.Sort((a, b) =>
        {
            float da = ChainDistance(a, headA, chainForward);
            float db = ChainDistance(b, headA, chainForward);
            return da.CompareTo(db);
        });

        Transform[] ordered = new Transform[parts.Count];
        ordered[0] = head;
        for (int i = 0; i < rest.Count; i++)
            ordered[i + 1] = rest[i];

        return ordered;
    }

    private float ChainDistance(Transform part, float headArc, bool forward)
    {
        float arc = ClosestArcOnPath(part.position);
        return forward
            ? Mathf.Repeat(arc - headArc, pathLength)
            : Mathf.Repeat(headArc - arc, pathLength);
    }

    private List<Transform> FindWaypointChildren()
    {
        List<Transform> result = new List<Transform>();

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child.name.StartsWith(waypointPrefix, System.StringComparison.Ordinal))
                result.Add(child);
        }

        result.Sort((a, b) =>
            ExtractIndex(a.name).CompareTo(ExtractIndex(b.name)));

        return result;
    }

    private int ExtractIndex(string name)
    {
        int separator = name.LastIndexOf('_');
        return separator >= 0 &&
            int.TryParse(name.Substring(separator + 1), out int index)
            ? index
            : int.MaxValue;
    }

    private float ComputeSpacing()
    {
        float largest = 0f;
        foreach (Transform part in orderedParts)
        {
            SpriteRenderer sr = part.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                Vector3 size = sr.bounds.size;
                largest = Mathf.Max(largest, Mathf.Max(size.x, size.y));
            }
        }
        return largest > 0.001f ? largest : 1f;
    }

    // ==========================================
    // ARC-LENGTH PATH MATH
    // ==========================================

    private void BuildArcTable()
    {
        waypointArc = new float[waypoints.Length];
        waypointArc[0] = 0f;

        for (int i = 1; i < waypoints.Length; i++)
            waypointArc[i] = waypointArc[i - 1] +
                Vector2.Distance(waypoints[i - 1], waypoints[i]);

        pathLength = waypointArc[waypoints.Length - 1] +
            Vector2.Distance(waypoints[waypoints.Length - 1], waypoints[0]);

        if (pathLength < 0.001f)
        {
            Debug.LogError("Snake path has zero length!");
            pathLength = 0.001f;
        }
    }

    private Vector2 ArcToPosition(float arc)
    {
        arc = Mathf.Repeat(arc, pathLength);

        for (int i = 0; i < waypoints.Length; i++)
        {
            float segmentEnd = (i == waypoints.Length - 1)
                ? pathLength
                : waypointArc[i + 1];

            if (arc <= segmentEnd || i == waypoints.Length - 1)
            {
                Vector2 a = waypoints[i];
                Vector2 b = waypoints[(i + 1) % waypoints.Length];
                float t = Mathf.InverseLerp(waypointArc[i], segmentEnd, arc);
                return Vector2.Lerp(a, b, t);
            }
        }

        return waypoints[0];
    }

    private Vector2 ArcToTangent(float arc)
    {
        arc = Mathf.Repeat(arc, pathLength);

        for (int i = 0; i < waypoints.Length; i++)
        {
            float segmentEnd = (i == waypoints.Length - 1)
                ? pathLength
                : waypointArc[i + 1];

            if (arc <= segmentEnd || i == waypoints.Length - 1)
            {
                Vector2 a = waypoints[i];
                Vector2 b = waypoints[(i + 1) % waypoints.Length];
                return (b - a).normalized;
            }
        }

        return Vector2.up;
    }

    /// <summary>Returns the arc length of the point on the path closest to p.</summary>
    private float ClosestArcOnPath(Vector2 p)
    {
        float bestDistance = float.MaxValue;
        float bestArc = 0f;

        for (int i = 0; i < waypoints.Length; i++)
        {
            Vector2 a = waypoints[i];
            Vector2 b = waypoints[(i + 1) % waypoints.Length];
            Vector2 segment = b - a;
            float lengthSquared = segment.sqrMagnitude;

            float t = lengthSquared < 0.0001f
                ? 0f
                : Mathf.Clamp01(Vector2.Dot(p - a, segment) / lengthSquared);

            Vector2 closest = a + t * segment;
            float distance = Vector2.Distance(p, closest);

            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestArc = waypointArc[i] + t * segment.magnitude;
            }
        }

        return bestArc;
    }

    // ==========================================
    // MOVEMENT
    // ==========================================

    private IEnumerator MovementLoop()
    {
        while (true)
        {
            if (!GameManager.isAlive)
                yield break;

            if (GameManager.isInMenu)
            {
                yield return null;
                continue;
            }

            headArc = Mathf.Repeat(
                headArc + speed * Time.fixedDeltaTime,
                pathLength
            );

            PlaceParts();

            yield return new WaitForFixedUpdate();
        }
    }

    /// <summary>Places the head and every body part at their path positions.</summary>
    private void PlaceParts(bool immediate = false)
    {
        // Head.
        Vector2 headPosition = ArcToPosition(headArc);
        Vector2 headTangent = ArcToTangent(headArc);

        if (headRb != null && !immediate)
            headRb.MovePosition(headPosition);
        else
            orderedParts[0].position = headPosition;

        ApplyRotation(orderedParts[0], headTangent);

        // Body and tail.
        for (int i = 1; i < orderedParts.Length; i++)
        {
            float arc = Mathf.Repeat(headArc - i * spacingValue, pathLength);
            Vector2 position = ArcToPosition(arc);
            Vector2 tangent = ArcToTangent(arc);

            Transform part = orderedParts[i];

            // The tail faces toward the body (forward along the path), which
            // matches the original RotateTail behaviour.
            Vector2 facing = tangent;

            if (immediate)
            {
                part.position = position;
            }
            else
            {
                Rigidbody2D rb = part.GetComponent<Rigidbody2D>();
                if (rb != null)
                    rb.MovePosition(position);
                else
                    part.position = position;
            }

            ApplyRotation(part, facing);
        }

        UpdateCornerFixes();
    }

    private void ApplyRotation(Transform part, Vector2 facing)
    {
        if (!rotateParts || facing == Vector2.zero)
            return;

        float angle = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg + rotationOffset;
        part.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    // ==========================================
    // CORNER FIXES
    // ==========================================

    private void UpdateCornerFixes()
    {
        if (cornerFixPrefab == null || waypoints.Length < 3)
            return;

        float bodyLength = (orderedParts.Length - 1) * spacingValue;
        float tailArc = headArc - bodyLength;

        for (int w = 0; w < waypoints.Length; w++)
        {
            // Forward distance from the tail to this corner.
            float distanceFromTail =
                Mathf.Repeat(waypointArc[w] - tailArc, pathLength);

            bool covered = distanceFromTail <= bodyLength + 0.001f;

            if (covered && !activeCornerFixes.ContainsKey(w))
                SpawnCornerFix(w);
            else if (!covered && activeCornerFixes.ContainsKey(w))
                RemoveCornerFix(w);
        }
    }

    private void SpawnCornerFix(int waypointIndex)
    {
        int previousIndex = (waypointIndex - 1 + waypoints.Length) % waypoints.Length;
        int nextIndex = (waypointIndex + 1) % waypoints.Length;

        Vector2 incoming =
            (waypoints[waypointIndex] - waypoints[previousIndex]).normalized;
        Vector2 outgoing =
            (waypoints[nextIndex] - waypoints[waypointIndex]).normalized;

        if (incoming == Vector2.zero || outgoing == Vector2.zero)
            return;

        // Straight corners need no fix.
        float cross = incoming.x * outgoing.y - incoming.y * outgoing.x;
        if (Mathf.Abs(cross) < 0.001f)
            return;

        float angle = Mathf.Atan2(incoming.y, incoming.x) * Mathf.Rad2Deg
            + cornerRotationOffset;

        Vector3 spawnPosition = new Vector3(
            waypoints[waypointIndex].x,
            waypoints[waypointIndex].y,
            transform.position.z
        );

        GameObject corner = Instantiate(
            cornerFixPrefab,
            spawnPosition,
            Quaternion.Euler(0f, 0f, angle),
            transform
        );

        corner.tag = "Untagged";
        activeCornerFixes.Add(waypointIndex, corner);
    }

    private void RemoveCornerFix(int waypointIndex)
    {
        if (activeCornerFixes.TryGetValue(waypointIndex, out GameObject corner))
        {
            if (corner != null)
                Destroy(corner);

            activeCornerFixes.Remove(waypointIndex);
        }
    }

    private void ClearCornerFixes()
    {
        foreach (GameObject corner in activeCornerFixes.Values)
            if (corner != null)
                Destroy(corner);

        activeCornerFixes.Clear();
    }

    private void OnDestroy()
    {
        ClearCornerFixes();
    }

    // ==========================================
    // EDITOR GIZMOS
    // ==========================================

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
}
