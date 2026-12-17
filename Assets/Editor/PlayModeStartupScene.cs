using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
internal static class PlayModeStartupScene
{
    private const string IntroScenePath = "Assets/Scenes/UI/IntroScreen.unity";

    static PlayModeStartupScene()
    {
        EditorSceneManager.playModeStartScene =
            AssetDatabase.LoadAssetAtPath<SceneAsset>(IntroScenePath);
    }
}
