using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    public int score = 0;

    public int countSameColor = 0; // 同色消去数
    public int countIsolated = 0; // 孤立して落ちた数
    public int combo = 1;   // コンボ数
    private float comboMultiplier; // コンボ倍率

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void ResetScore()
    {
        score = 0;
        countSameColor = 0;
        countIsolated = 0;
        combo = 1;
        comboMultiplier = 1f;
        PlayUI.Instance?.UpdateScore(score);
    }

    // スコアの加算
    public void AddScore()
    {
        // コンボによる倍率の計算
        ComboMultiplier();

        // 獲得点 = (同色消去数 × 10 + 孤立して落ちた数 × 20) × コンボ倍率
        score += (int)((countSameColor * 10 + countIsolated * 20) * comboMultiplier);

        PlayUI.Instance?.UpdateScore(score);
    }

    // コンボ倍率の計算
    private void ComboMultiplier()
    {
        if(combo <= 0) combo = 1;

        switch(combo)
        {
            case 1:
                comboMultiplier = 1f;
                break;
            case 2:
                comboMultiplier = 1.5f;
                break;
            case 3:
                comboMultiplier = 2f;
                break;
            default:
                comboMultiplier = 2.5f; // コンボ数が3以上の場合は2.5倍
                break;
        }
    }
}
