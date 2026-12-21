using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 배치 확인용 오브젝트를 열린 씬에 붙이고 떼는 메뉴. 커밋하지 않는다.
/// </summary>
public static class BattleFieldTesterMenu
{
    [MenuItem("Battle/배치 확인용 붙이기")]
    private static void Attach()
    {
        BattleGridView allyView = null;
        BattleGridView enemyView = null;
        foreach (BattleGridView view in Object.FindObjectsByType<BattleGridView>(FindObjectsSortMode.None))
        {
            if (view.Team == BattleTeam.Ally)
            {
                allyView = view;
            }
            else
            {
                enemyView = view;
            }
        }

        if (allyView == null || enemyView == null)
        {
            Debug.LogError("전장이 없음. Assets/1.Scenes/Battle 씬을 연 뒤 다시 누르기");
            return;
        }

        BattleManager battle = Object.FindFirstObjectByType<BattleManager>();
        if (battle == null)
        {
            Debug.LogError("씬에 BattleManager가 없음");
            return;
        }

        GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
        if (gameManager == null)
        {
            Debug.LogError("씬에 GameManager가 없음");
            return;
        }

        Detach();

        BattleFieldTester tester = new GameObject("BattleFieldTester").AddComponent<BattleFieldTester>();
        SerializedObject data = new SerializedObject(tester);
        data.FindProperty("gameManager").objectReferenceValue = gameManager;
        data.FindProperty("battle").objectReferenceValue = battle;
        data.FindProperty("allyView").objectReferenceValue = allyView;
        data.FindProperty("enemyView").objectReferenceValue = enemyView;
        data.FindProperty("markerPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SpriteRenderer>("Assets/3.Prefabs/Battle/GridCell.prefab");
        FillAllyBodies(data.FindProperty("allyBodies"));
        data.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("배치 확인용을 붙임. 재생하면 클릭으로 배치하고 싸울 수 있음");
    }

    private static void FillAllyBodies(SerializedProperty bodies)
    {
        string[] unitTypeIds = { "warrior", "archer", "rogue", "mage" };
        string[] prefabNames = { "Warrior", "Archer", "Rogue", "Mage" };
        bodies.arraySize = unitTypeIds.Length;
        for (int i = 0; i < unitTypeIds.Length; i++)
        {
            string path = $"Assets/3.Prefabs/Battle/Units/{prefabNames[i]}.prefab";
            SerializedProperty entry = bodies.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("unitTypeId").stringValue = unitTypeIds[i];
            entry.FindPropertyRelative("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<UnitMotionAnimator>(path);
        }
    }

    [MenuItem("Battle/배치 확인용 떼기")]
    private static void Detach()
    {
        foreach (BattleFieldTester tester in Object.FindObjectsByType<BattleFieldTester>(FindObjectsSortMode.None))
        {
            Object.DestroyImmediate(tester.gameObject);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
    }

    [MenuItem("Battle/배치 확인용 붙이기", true)]
    [MenuItem("Battle/배치 확인용 떼기", true)]
    private static bool IsEditing()
    {
        return !Application.isPlaying;
    }
}
