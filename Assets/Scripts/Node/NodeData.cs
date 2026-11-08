using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NodeData", menuName = "Scriptable Objects/NodeData/ChangeScene")]
public class NodeData : ScriptableObject
{
    public int nodeID;
    public string nodeName;
    public NodeType nodeType;

    [Header("UI")]
    public Sprite nodeIcon;
}
