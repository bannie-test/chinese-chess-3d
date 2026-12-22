using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace DanGian.Game.Editor
{
    /// <summary>
    /// Menu "Dân Gian → Tạo scene chơi thử": tạo scene trống và đưa vào Build Settings.
    /// Game tự dựng mọi thứ bằng code khi bấm Play, nên scene chỉ cần trống.
    /// </summary>
    public static class DanGianSceneMenu
    {
        private const string ScenePath = "Assets/DanGian/Scenes/Main.unity";

        [MenuItem("Dân Gian/Tạo scene chơi thử")]
        public static void CreateScene()
        {
            if (!AssetDatabase.IsValidFolder("Assets/DanGian/Scenes"))
                AssetDatabase.CreateFolder("Assets/DanGian", "Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
    }
}
