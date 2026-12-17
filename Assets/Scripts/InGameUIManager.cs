using UnityEngine;
using UnityEngine.UI;

public class InGameUIManager : MonoBehaviour
{
    [SerializeField] private Text levelText;

    private void Start()
    {
        if (levelText == null)
            levelText = GetComponent<Text>();
        
        UpdateLevelText();
    }

    private void OnEnable()
    {
        UpdateLevelText();
    }

    public void UpdateLevelText()
    {
        if (levelText != null)
            levelText.text = $"Level: {GameManager.currentLevel}";
    }
}
