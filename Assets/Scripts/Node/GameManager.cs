using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public int roundNumber = 1;
    public CharacterStatsSO pendingEnemy;

    [Header("Node Runtime Data")]
    public List<int> nodeHistory = new List<int>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        ClearNodeHistory();
    }

    public void NextRound()
    {
        roundNumber++;
        Debug.Log("Round: " + roundNumber);
    }

    public void ClearNodeHistory()
    {
        nodeHistory.Clear();
        nodeHistory.Add(0); // 시작 노드 인덱스 추가
    }
}
