using UnityEngine;

[CreateAssetMenu(fileName = "CharacterStats", menuName = "Scriptable Objects/CharacterStats")]
public class CharacterStatsSO : ScriptableObject
{
    [Header("=== ±‚∫ª Ω∫≈» ===")]
    public string characterName;
    public float maxHp = 100f;
    public float attackPower = 20f;
    public float defensePower = 10f;
}
