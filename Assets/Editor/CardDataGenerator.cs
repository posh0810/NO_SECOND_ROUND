using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CardDataGenerator
{
    [MenuItem("Tools/Generate Card Data From Scene")]
    public static void Generate()
    {
        const string folder = "Assets/Scripts/Card_DATA";

        if (!AssetDatabase.IsValidFolder("Assets/Scripts"))
            AssetDatabase.CreateFolder("Assets", "Scripts");
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/Scripts", "Card_DATA");

        // 씬의 모든 오브젝트 수집 (비활성 포함)
        var all = new List<GameObject>();
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            CollectAll(root, all);

        int created = 0, skipped = 0;

        foreach (var go in all)
        {
            string name = go.name;

            // "Card_" 으로 시작하지 않으면 스킵
            if (!name.StartsWith("Card_")) continue;

            // 복사본 "(1)" 등 스킵
            if (name.Contains("(")) continue;

            // CardType 판별 (Card_[Type]_[Name...] 형식)
            string[] parts = name.Split('_');
            if (parts.Length < 3) continue; // Card_Aikido 같은 베이스 오브젝트 스킵

            if (!TryGetCardType(parts[1], out CardType cardType)) continue;

            // Ultimate_on / Ultimate_off UI 상태 오브젝트 스킵
            if (name.EndsWith("_on") || name.EndsWith("_off")) continue;

            // 자식에서 Title / Description TMP 찾기
            string cardName = "";
            string description = "";

            foreach (var tmp in go.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (tmp.gameObject.name == "Text (TMP)_Title")
                    cardName = tmp.text;
                else if (tmp.gameObject.name == "Text (TMP)_Description")
                    description = tmp.text;
            }

            if (string.IsNullOrEmpty(cardName))
            {
                Debug.LogWarning($"[CardDataGenerator] 타이틀 텍스트 없음: {name}");
                skipped++;
                continue;
            }

            string assetPath = $"{folder}/{name}.asset";

            // 이미 존재하면 스킵
            if (AssetDatabase.LoadAssetAtPath<CardData>(assetPath) != null)
            {
                skipped++;
                continue;
            }

            var data = ScriptableObject.CreateInstance<CardData>();
            data.cardName = cardName;
            data.description = description;
            data.cardType = cardType;
            data.apCost = 1;
            data.effects = new CardEffectSO[0];

            AssetDatabase.CreateAsset(data, assetPath);
            created++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"<color=cyan>[CardDataGenerator] 완료 — 생성: {created}개 / 스킵: {skipped}개</color>");
    }

    static bool TryGetCardType(string segment, out CardType result)
    {
        switch (segment)
        {
            case "Aikido":   result = CardType.Aikido;   return true;
            case "Boxing":   result = CardType.Boxing;   return true;
            case "Instinct": result = CardType.Instinct; return true;
            default:         result = default;           return false;
        }
    }

    static void CollectAll(GameObject go, List<GameObject> list)
    {
        list.Add(go);
        foreach (Transform child in go.transform)
            CollectAll(child.gameObject, list);
    }
}
