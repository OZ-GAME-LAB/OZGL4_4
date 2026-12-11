using UnityEngine;
using UnityEditor;
using System.IO;
using System;



//CardDataSO의 SO에셋들을 Spade_A부터 Diamond_K까지 52개 만들어주는 커스텀 에디터
public class CardDataGenerator : EditorWindow
{
    //저장경로
    private const string SAVE_PATH = "Assets/Resources/SOs/Cards";

    [MenuItem("Tools/Card Data Generator")]
    public static void ShowWindow()
    {
        GetWindow<CardDataGenerator>("Card Data Generator");
    }

    private void OnGUI()
    {
        GUILayout.Space(10);

        EditorGUILayout.LabelField("Card Data Generator", EditorStyles.boldLabel);

        GUILayout.Space(10);

        EditorGUILayout.LabelField("Save Path", SAVE_PATH);

        GUILayout.Space(15);

        if(GUILayout.Button("Create Base Deck(52)", GUILayout.Height(35)))
        {
            CreateBaseDeck();
        }
    }

    private void CreateBaseDeck()
    {
        //저장 폴더가 없으면 생성한다.
        if (!AssetDatabase.IsValidFolder(SAVE_PATH))
        {
            //저장폴더 문구를 /로 스플릿하여 배열에 저장
            string[] folders = SAVE_PATH.Split('/');

            string currentPath = folders[0];

            for (int i = 1; i < folders.Length; i++)
            {
                string nextPath = currentPath + "/" + folders[i];

                if (!AssetDatabase.IsValidFolder(nextPath))
                {
                    AssetDatabase.CreateFolder(currentPath, folders[i]);
                }

                currentPath = nextPath;
            }
        }

        int createdCount = 0;
        int skippedCount = 0;

        //문양 순회
        foreach (Suit suit in Enum.GetValues(typeof(Suit)))
        {
            //숫자 순회
            foreach (Rank rank in Enum.GetValues(typeof(Rank)))
            {
                string rankName = rank switch
                {

                    Rank.Ace => "A",
                    Rank.Jack => "J",
                    Rank.Queen => "Q",
                    Rank.King => "K",

                    //A, J, Q, K 이외는 열거형의 상수를 읽어 String 값으로 변형
                    _ => ((int)rank).ToString()
                };

                //카드의 ID는 문양_글자 형식 예) Spade_A
                string cardID = $"{suit}_{rankName}";
                string assetPath = $"{SAVE_PATH}/{cardID}.Asset";

                //동일한 이름으로 이미 에셋이 만들어져 있다면 건너뛴다.
                if(AssetDatabase.LoadAssetAtPath<CardDataSO>(assetPath) != null)
                {
                    skippedCount++;
                    continue;
                }

                //SO 에셋을 생성함
                CardDataSO cardData = ScriptableObject.CreateInstance<CardDataSO>();

                //SerializedObject를 통해 private 필드를 설정
                SerializedObject serializedCard = new SerializedObject(cardData);

                serializedCard.FindProperty("cardID").stringValue = cardID;
                serializedCard.FindProperty("suit").enumValueIndex = (int)suit;
                serializedCard.FindProperty("rank").enumValueIndex = (int)rank - 1;

                serializedCard.ApplyModifiedPropertiesWithoutUndo();

                AssetDatabase.CreateAsset(cardData, assetPath);
                createdCount++;

            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Card Data Generator", $"작업 완료. 생성 : {createdCount}, 스킵 수 : {skippedCount}", "확인");



    }
}
