using UnityEngine;

/// <summary>
/// A collectable powerup placed in a level. On contact with the player it
/// applies a temporary (or instant) effect and then destroys itself.
///
/// Assign a tag matching one of the PowerupType values in the Inspector so
/// PlayerMovement knows which effect to apply.
/// </summary>
public class Powerup : MonoBehaviour
{
    public enum PowerupType
    {
        Shield,
        SpeedBoost,
        SlowDown,
        ScoreBoost,
    }

    [Tooltip("Which effect this powerup grants. Must match the GameObject tag.")]
    public PowerupType type;

    [Tooltip("How long the effect lasts in seconds (ignored for ScoreBoost).")]
    [SerializeField, Min(0f)] private float duration = 5f;

    [Tooltip("Magnitude of the effect. Speed multiplier for SpeedBoost, "
        + "slow multiplier for SlowDown, points added for ScoreBoost.")]
    [SerializeField, Min(0f)] private float magnitude = 1.5f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        var player = other.GetComponent<PlayerMovement>();
        if (player == null)
            return;

        Apply(player);

        // Consume the powerup.
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void Apply(PlayerMovement player)
    {
        switch (type)
        {
            case PowerupType.Shield:
                player.ActivateShield();
                break;
            case PowerupType.SpeedBoost:
                player.ActivateSpeedBoost(duration, magnitude);
                break;
            case PowerupType.SlowDown:
                player.ActivateSlowDown(duration, magnitude);
                break;
            case PowerupType.ScoreBoost:
                GameManager.score += Mathf.RoundToInt(magnitude);
                GameManager.PlayShieldSound();
                break;
        }
    }
}
