using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Grid-based player controller.
/// The player moves one whole tile per input press, sliding smoothly to the
/// target tile. Movement is driven by a Rigidbody2D so walls block the slide,
/// and touching a "Snake" collider kills the player. Reaching an "End" trigger
/// asks the UIManager to show the next-level screen.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    /// <summary>Cached physics body used for all movement.</summary>
    private Rigidbody2D rb;

    /// <summary>True while a step coroutine is running, to block new input mid-step.</summary>
    private bool isMoving = false;

    /// <summary>Set once the player dies so no further input or movement is processed.</summary>
    private bool hasDied;

    /// <summary>Latest held direction, consumed once each tile step completes.</summary>
    private Vector2 heldDirection;

    /// <summary>Time when another player step may start.</summary>
    private float nextStepTime;

    [Tooltip("How many world units the player travels per input step (1 = one grid tile).")]
    [SerializeField, Min(0.01f)] private float stepDistance = 1f;

    [Tooltip("Movement speed in units per second during a step.")]
    [SerializeField, Min(0.01f)] private float speed = 5f;

    [Tooltip("Pause between grid steps while a direction is held.")]
    [SerializeField, Min(0f)] private float repeatPause = 0.15f;

    [Tooltip("Transform whose position the player snaps to on spawn.")]
    [SerializeField] private Transform startPosition;

    [Tooltip("UIManager used to show the next-level screen when the End trigger is reached.")]
    [SerializeField] private UIManager uiManager;

    [Tooltip("Shield visual object shown while protection is active.")]
    public GameObject shieldPrefab;

    [Tooltip("Optional shield pickup prefab reference.")]
    public GameObject shieldPickupPrefab;

    [Tooltip("How long the shield protects the player, in seconds.")]
    [SerializeField, Min(0f)] private float shieldDuration = 5f;

    /// <summary>The running shield countdown, so another pickup restarts it.</summary>
    private Coroutine shieldTimer;

    /// <summary>True while the shield protects the player from snake collisions.</summary>
    private bool shieldActive;

    /// <summary>Multiplier applied to movement speed while a speed boost is active.</summary>
    private float speedMultiplier = 1f;

    /// <summary>Multiplier applied to movement speed while a slow-down is active.</summary>
    private float slowMultiplier = 1f;

    /// <summary>Countdown coroutine for an active speed boost.</summary>
    private Coroutine speedTimer;

    /// <summary>Countdown coroutine for an active slow-down.</summary>
    private Coroutine slowTimer;

    /// <summary>Snake colliders whose contact with the player is currently disabled.</summary>
    private readonly HashSet<Collider2D> ignoredSnakeColliders = new HashSet<Collider2D>();

    /// <summary>Cached player colliders for shield collision management.</summary>
    private Collider2D[] playerColliders;

    /// <summary>Cached reference to all active snakes.</summary>
    private List<SnakeMovement> cachedSnakes = new List<SnakeMovement>();

    /// <summary>
    /// Configures the rigidbody for grid movement, places the player at the
    /// start position and snaps it to a whole grid tile.
    /// </summary>
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        // Keep malformed inspector data from creating a zero-duration or
        // divide-by-zero movement step in a build.
        stepDistance = Mathf.Max(0.01f, stepDistance);
        speed = Mathf.Max(0.01f, speed);
        repeatPause = Mathf.Max(0f, repeatPause);
        shieldDuration = Mathf.Max(0f, shieldDuration);

        // Force optimal settings for grid physics
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        if (startPosition == null)
        {
            Debug.LogError($"{nameof(PlayerMovement)} on {name} needs a start position.", this);
            enabled = false;
            return;
        }

        rb.position = startPosition.position;
        rb.linearVelocity = Vector2.zero;

        // Cache player colliders for shield collision management
        playerColliders = GetComponentsInChildren<Collider2D>(true);

        SetShieldVisual(false);

        // Snap starting position to grid
        rb.position = new Vector2(
            Mathf.Round(rb.position.x),
            Mathf.Round(rb.position.y)
        );
    }

    private void OnEnable()
    {
        RefreshSnakeCache();
    }

    private void OnDisable()
    {
        cachedSnakes.Clear();
    }

    /// <summary>
    /// Refreshes the cached list of active snakes. Call when snakes are spawned/despawned.
    /// </summary>
    public void RefreshSnakeCache()
    {
        cachedSnakes.Clear();
        cachedSnakes.AddRange(FindObjectsByType<SnakeMovement>(FindObjectsInactive.Exclude));
    }

    /// <summary>
    /// Input System callback for the move action.
    /// Ignored when dead, in a menu, already moving, or the stick is in its dead zone.
    /// Locks the input to one axis (whichever is stronger) and starts a step.
    /// </summary>
    /// <param name="value">Raw 2D input vector from the Move action.</param>
    private void OnMove(InputValue value)
    {
        if (hasDied || !GameManager.isAlive) return;
        if (GameManager.isInMenu) return;

        Vector2 input = value.Get<Vector2>();

        if (input.sqrMagnitude < 0.1f)
        {
            heldDirection = Vector2.zero;
            return;
        }

        // Choose a single cardinal direction: the dominant axis wins.
        Vector2 direction;
        if (Mathf.Abs(input.x) > Mathf.Abs(input.y))
        {
            direction = new Vector2(Mathf.Sign(input.x), 0f);
        }
        else
        {
            direction = new Vector2(0f, Mathf.Sign(input.y));
        }

        heldDirection = direction;
        if (!isMoving && Time.time >= nextStepTime)
            StartCoroutine(SmoothMove(direction));
    }

    /// <summary>
    /// Slides the player one tile in the given direction over a fixed duration,
    /// then snaps to either the exact target (clear path) or the nearest grid
    /// tile (blocked by a wall). The loop is time-based, so a wall collision
    /// can never lock it up.
    /// </summary>
    /// <param name="direction">Unit vector along a single axis.</param>
    private IEnumerator SmoothMove(Vector2 direction)
    {
        if (hasDied)
            yield break;

        isMoving = true;

        // Face the direction of travel before the step begins.
        FlipPlayerSprite(direction);

        GameManager.PlayMoveSound();

        Vector2 startPosition = rb.position;
        Vector2 targetPosition = startPosition + direction * stepDistance;
        
        // Calculate exactly how long this movement step should take
        float effectiveSpeed = speed * speedMultiplier * slowMultiplier;
        float travelDuration = stepDistance / effectiveSpeed;
        float elapsedTime = 0f;

        // This loop tracks time, so it NEVER locks up when colliding with a wall
        while (elapsedTime < travelDuration)
        {
            elapsedTime += Time.fixedDeltaTime;
            
            Vector2 nextPosition = Vector2.MoveTowards(
                rb.position,
                targetPosition,
                effectiveSpeed * Time.fixedDeltaTime
            );

            rb.MovePosition(nextPosition);

            yield return new WaitForFixedUpdate();
        }

        // Grid Alignment Check after step completion:
        if (Vector2.Distance(rb.position, targetPosition) < 0.1f)
        {
            // If the path was clear, snap to the exact mathematical target
            rb.position = targetPosition;
        }
        else
        {
            // If blocked by a wall, physics kept us outside. 
            // Snap cleanly to the nearest whole integer grid tile.
            rb.position = new Vector2(
                Mathf.Round(rb.position.x),
                Mathf.Round(rb.position.y)
            );
        }

        isMoving = false;
        nextStepTime = Time.time + repeatPause;

        // Safety check: complete the level if the player landed on an End tile
        // but the 2D trigger event did not fire.
        CheckForEndAtCurrentPosition();

        // Repeat only after landing on the next grid tile. The held direction
        // is updated by the input system and cleared as soon as the button lifts.
        if (!hasDied && GameManager.isAlive && !GameManager.isInMenu && heldDirection != Vector2.zero)
        {
            float remainingPause = nextStepTime - Time.time;
            if (remainingPause > 0f)
                yield return new WaitForSeconds(remainingPause);

            if (!hasDied && GameManager.isAlive && !GameManager.isInMenu && heldDirection != Vector2.zero && Time.time >= nextStepTime)
                StartCoroutine(SmoothMove(heldDirection));
            else
                isMoving = false;
        }
        else
        {
            isMoving = false;
        }
    }

    /// <summary>
    /// Mirrors the player sprite horizontally (flip along the Y axis) to face
    /// left or right. Vertical movement leaves the current facing unchanged.
    /// </summary>
    /// <param name="direction">Unit vector of the current step.</param>
    private void FlipPlayerSprite(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) < 0.001f)
            return;

        Vector3 scale = transform.localScale;
        scale.x = direction.x > 0f ? Mathf.Abs(scale.x) : -Mathf.Abs(scale.x);
        transform.localScale = scale;
    }

    private void SetShieldVisual(bool active)
    {
        if (shieldPrefab != null && shieldPrefab.activeSelf != active)
            shieldPrefab.SetActive(active);
    }

    /// <summary>
    /// Kills the player when it collides with anything tagged "Snake".
    /// Uses the root transform so child colliders of the snake also count.
    /// </summary>
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.transform.root.CompareTag("Snake"))
            return;

        if (shieldActive)
        {
            // If a snake collider became active between shield refreshes,
            // disable this pair immediately and let the player keep moving.
            Collider2D snakeCollider = collision.collider;
            Collider2D playerCollider = collision.otherCollider;
            if (snakeCollider != null && playerCollider != null)
            {
                Physics2D.IgnoreCollision(playerCollider, snakeCollider, true);
                ignoredSnakeColliders.Add(snakeCollider);
            }
            return;
        }

        if (!hasDied)
        {
            Die();
        }
    }

    /// <summary>
    /// Handles player death: flips the global alive flag, stops every snake,
    /// halts all coroutines/velocity, and freezes the rigidbody in place so the
    /// corpse cannot be pushed around while the Game Over screen appears.
    /// </summary>
    private void Die()
    {
        if (hasDied)
            return;

        hasDied = true;
        isMoving = false;
        GameManager.isAlive = false;
        GameManager.PlayDeathSound();

        // Snake movement uses grid transforms and can be halfway through a
        // coroutine when this collision happens. Disable every controller
        // immediately so no remaining step or corner update can move through
        // the player after death.
        foreach (SnakeMovement snake in cachedSnakes)
        {
            if (snake != null)
                snake.StopMovement();
        }

        StopAllCoroutines();

        // If the shield was active, restore snake collisions before the death
        // freeze so no stale ignore state is left behind.
        if (shieldActive)
        {
            shieldActive = false;
            SetShieldVisual(false);
            RestoreSnakeCollisions();
        }

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        // Keep the player dynamic so it can still physically contact the
        // snake's kinematic rigidbody. Freeze every axis so that contact
        // resolution cannot shove the dead player out of position.
        rb.constraints = RigidbodyConstraints2D.FreezeAll;
    }

    /// <summary>
    /// Turns the shield on and starts (or restarts) its countdown. While active,
    /// the player passes straight through snake colliders; when the timer ends
    /// the shield is switched off and collisions are restored.
    /// </summary>
    public void ActivateShield()
    {
        shieldActive = true;
        SetShieldVisual(true);
        GameManager.PlayShieldSound();
        IgnoreSnakeCollisions();

        // If another shield is collected while one is already running, cancel
        // the old timer so the new one gives the full duration.
        if (shieldTimer != null)
            StopCoroutine(shieldTimer);

        shieldTimer = StartCoroutine(ShieldCountdown());
    }

    /// <summary>
    /// Temporarily multiplies the player's movement speed. Calling while a
    /// boost is already active restarts the timer with the new duration.
    /// </summary>
    /// <param name="duration">Seconds the boost lasts.</param>
    /// <param name="multiplier">Speed multiplier (2 = twice as fast).</param>
    public void ActivateSpeedBoost(float duration, float multiplier)
    {
        speedMultiplier = multiplier;
        GameManager.PlayShieldSound();

        if (speedTimer != null)
            StopCoroutine(speedTimer);

        speedTimer = StartCoroutine(SpeedCountdown(duration));
    }

    /// <summary>
    /// Temporarily reduces the player's movement speed. Calling while a
    /// slow-down is already active restarts the timer with the new duration.
    /// </summary>
    /// <param name="duration">Seconds the slow-down lasts.</param>
    /// <param name="multiplier">Speed multiplier (0.5 = half as fast).</param>
    public void ActivateSlowDown(float duration, float multiplier)
    {
        slowMultiplier = multiplier;
        GameManager.PlayShieldSound();

        if (slowTimer != null)
            StopCoroutine(slowTimer);

        slowTimer = StartCoroutine(SlowCountdown(duration));
    }

    private IEnumerator SpeedCountdown(float duration)
    {
        yield return new WaitForSeconds(duration);
        speedMultiplier = 1f;
        speedTimer = null;
    }

    private IEnumerator SlowCountdown(float duration)
    {
        yield return new WaitForSeconds(duration);
        slowMultiplier = 1f;
        slowTimer = null;
    }

    /// <summary>
    /// Disables physics contact between the player and every currently active
    /// snake collider so the player can move through them unhindered.
    /// Also catches snakes overlapping the player at the moment of activation.
    /// </summary>
    private void IgnoreSnakeCollisions()
    {
        if (playerColliders == null || playerColliders.Length == 0)
            return;

        foreach (SnakeMovement snake in cachedSnakes)
        {
            if (snake == null || !snake.gameObject.activeInHierarchy)
                continue;

            Collider2D[] colliders = snake.GetComponentsInChildren<Collider2D>(true);

            foreach (Collider2D snakeCollider in colliders)
            {
                if (snakeCollider == null)
                    continue;

                if (!snakeCollider.enabled || !snakeCollider.gameObject.activeInHierarchy)
                {
                    ignoredSnakeColliders.Remove(snakeCollider);
                    continue;
                }

                // Ignore each pair once. If a collider is disabled and later
                // re-enabled, the inactive pass above removes it so it is
                // registered again here.
                if (!ignoredSnakeColliders.Add(snakeCollider))
                    continue;

                foreach (Collider2D playerCollider in playerColliders)
                {
                    if (playerCollider != null && playerCollider.enabled &&
                        playerCollider.gameObject.activeInHierarchy)
                        Physics2D.IgnoreCollision(playerCollider, snakeCollider, true);
                }
            }
        }
    }

    /// <summary>
    /// Restores physics contact with every snake collider that was ignored while
    /// the shield was active, so touching a snake can kill the player again.
    /// </summary>
    private void RestoreSnakeCollisions()
    {
        if (playerColliders == null)
            return;

        foreach (Collider2D playerCollider in playerColliders)
        {
            if (playerCollider == null)
                continue;

            foreach (Collider2D snakeCollider in ignoredSnakeColliders)
            {
                if (snakeCollider != null)
                    Physics2D.IgnoreCollision(playerCollider, snakeCollider, false);
            }
        }

        ignoredSnakeColliders.Clear();
    }

    /// <summary>
    /// Keeps the shield on for <see cref="shieldDuration"/> seconds, then
    /// turns it off, restores collisions and clears the coroutine handle.
    /// </summary>
    private IEnumerator ShieldCountdown()
    {
        yield return new WaitForSeconds(shieldDuration);

        // Let an in-progress pass finish. Turning collisions back on while the
        // player is still inside a snake can stop the move or kill the player
        // before they clear the snake.
        while (IsTouchingSnake())
            yield return new WaitForFixedUpdate();

        shieldActive = false;
        SetShieldVisual(false);
        RestoreSnakeCollisions();
        shieldTimer = null;
    }

    private bool IsTouchingSnake()
    {
        if (playerColliders == null || playerColliders.Length == 0)
            return false;

        foreach (SnakeMovement snake in cachedSnakes)
        {
            if (snake == null || !snake.gameObject.activeInHierarchy)
                continue;

            Collider2D[] snakeColliders = snake.GetComponentsInChildren<Collider2D>(true);
            foreach (Collider2D playerCollider in playerColliders)
            {
                if (playerCollider == null || !playerCollider.enabled ||
                    !playerCollider.gameObject.activeInHierarchy)
                    continue;

                foreach (Collider2D snakeCollider in snakeColliders)
                {
                    if (snakeCollider == null || !snakeCollider.enabled ||
                        !snakeCollider.gameObject.activeInHierarchy)
                        continue;

                    ColliderDistance2D distance =
                        Physics2D.Distance(playerCollider, snakeCollider);
                    if (distance.isOverlapped || distance.distance <= 0.01f)
                        return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Triggers the next-level flow when the player enters the level's End trigger.
    /// Falls back to checking the object's tag if the collider itself is untagged,
    /// and works even when no UIManager was assigned in the Inspector.
    /// </summary>
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("End") || other.transform.root.CompareTag("End"))
        {
            TryFinishLevel();
        }

        if (other.CompareTag("Shield") || other.transform.root.CompareTag("Shield"))
        {
            ActivateShield();
            // Disable the object that was actually collected. The inspector
            // reference is optional and may point to a prefab asset instead
            // of this scene instance.
            other.gameObject.SetActive(false);
        }

        if (other.CompareTag("SpeedBoost") || other.transform.root.CompareTag("SpeedBoost"))
        {
            ActivateSpeedBoost(5f, 2f);
            other.gameObject.SetActive(false);
        }

        if (other.CompareTag("SlowDown") || other.transform.root.CompareTag("SlowDown"))
        {
            ActivateSlowDown(5f, 0.5f);
            other.gameObject.SetActive(false);
        }

        if (other.CompareTag("ScoreBoost") || other.transform.root.CompareTag("ScoreBoost"))
        {
            GameManager.score += 50;
            GameManager.PlayShieldSound();
            other.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Called after each step as a safety net: if the player's snapped tile is
    /// at an object tagged "End", the level completes even when the 2D trigger
    /// event was missed (e.g. the End collider was not set to Is Trigger).
    /// </summary>
    private void CheckForEndAtCurrentPosition()
    {
        if (hasDied || GameManager.isInMenu)
            return;

        Collider2D[] nearby = Physics2D.OverlapPointAll(rb.position);

        foreach (Collider2D hit in nearby)
        {
            if (hit != null && (hit.CompareTag("End") || hit.transform.root.CompareTag("End")))
            {
                TryFinishLevel();
                return;
            }
        }
    }

    /// <summary>
    /// Plays the completion sound and asks a UIManager to show the next-level
    /// screen. Uses the Inspector reference when set, otherwise finds any
    /// active UIManager (including one in an additively loaded overlay scene).
    /// Guarded so the flow can only run once.
    /// </summary>
    private bool levelCompleteTriggered;

    private void TryFinishLevel()
    {
        if (levelCompleteTriggered || hasDied || !GameManager.isAlive)
            return;

        levelCompleteTriggered = true;

        GameManager.PlayLevelCompleteSound();

        UIManager manager = uiManager;
        if (manager == null)
            manager = FindAnyObjectByType<UIManager>();

        if (manager != null)
        {
            manager.ShowNextLevelScreen();
        }
        else
        {
            Debug.LogError("No UIManager found to show the next-level screen.", this);
        }
    }
}
