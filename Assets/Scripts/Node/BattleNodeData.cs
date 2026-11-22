using UnityEngine;

[CreateAssetMenu(fileName = "BattleNodeData", menuName = "Scriptable Objects/NodeData/BattleNodeData")]
public class BattleNodeData : NodeData
{
    [Header("Battle Settings")]
    public CharacterStatsSO enemyData;
}
