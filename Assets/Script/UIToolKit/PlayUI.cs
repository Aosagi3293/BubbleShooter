using UnityEngine;
using UnityEngine.UIElements;

public class PlayUI : MonoBehaviour
{
    public static PlayUI Instance {get; private set;}

    private VisualElement root;
    private Label labelScore;
    private Label labelShootCount;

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

    private void OnEnable()
    {
        var uiDocument = GetComponent<UIDocument>();
        if (uiDocument == null) return;

        root = uiDocument.rootVisualElement;
        if (root == null) return;

        labelScore = root.Q<Label>("ScoreText");
        labelShootCount = root.Q<Label>("CountText");
    }

    // スコアの更新
    public void UpdateScore(int score)
    {
        labelScore.text = $"Score: {score}";
    }

    // バブルの降下までの残り発射回数をUIに反映
    public void UpdateShootCount(int count)
    {
        labelShootCount.text = $"{count} ターン";
    }

    // UIの表示・非表示を切り替える
    public void UpdateUI(bool isVisible)
    {
        root.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
