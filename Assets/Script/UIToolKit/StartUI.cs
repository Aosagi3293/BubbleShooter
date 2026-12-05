using UnityEngine;
using UnityEngine.UIElements;

public class StartUI : MonoBehaviour
{
    public static StartUI Instance {get; private set;}

    private VisualElement root;
    private Button startButton;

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

        startButton = root.Q<Button>("ButtonStart");

        startButton.clicked += () =>
        {
            GameManager.Instance.ChangeGameMode(GameMode.Play);
        };
    }

    // UIの表示・非表示を切り替える
    public void UpdateUI(bool isVisible)
    {
        root.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
