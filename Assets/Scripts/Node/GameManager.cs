using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public int roundNumber = 1;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // ¾ÀÀÌ ¹Ù²î¾îµµ À¯Áö!
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void NextRound()
    {
        roundNumber++;
        Debug.Log("Round: " + roundNumber);
    }
}
