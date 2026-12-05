using UnityEngine;
using UnityEngine.UIElements;

public class ResultUI : MonoBehaviour
{
    public static ResultUI Instance {get; private set;}

    private VisualElement root;

    private Label labelScore;
    private Button RestartButton;

    private void Awake()
    {
        if(Instance == null)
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
        root = GetComponent<UIDocument>().rootVisualElement;

        labelScore = root.Q<Label>("ScoreText");
        RestartButton = root.Q<Button>("RestartButton");

        RestartButton.clicked += () =>
        {
            GameManager.Instance.ChangeGameMode(GameMode.Start);
        };
    }

    // UIの表示・非表示を切り替える
    public void UpdateUI(bool isVisible)
    {
        root.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;

        ScoreTextUpdate();
    }

    // スコアの表示
    private void ScoreTextUpdate()
    {
        labelScore.text = $"{ScoreManager.Instance.score}";
    }
}
