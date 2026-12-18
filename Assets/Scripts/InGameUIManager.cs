using TMPro;
using UnityEngine;

public class InGameUIManager : MonoBehaviour
{
    [SerializeField] private TMP_Text levelText;

    private void Start()
    {
        if (levelText == null)
            levelText = GetComponentInChildren<TMP_Text>(true);

        UpdateLevelText();
    }

    private void OnEnable()
    {
        UpdateLevelText();
    }

    public void UpdateLevelText()
    {
        if (levelText != null)
            levelText.text = $"Level {GameManager.currentLevel}";
    }
}
