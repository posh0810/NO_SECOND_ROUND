using UnityEngine;

[CreateAssetMenu(fileName = "EffectNodeData", menuName = "Scriptable Objects/NodeData/EffectNodeData")]
public class EffectNodeData : NodeData
{
    [Header("Effect Settings")]
    public EffectType effectType;
    public int amount;
}
