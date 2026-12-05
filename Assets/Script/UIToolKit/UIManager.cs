using UnityEngine;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance {get; private set;}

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

    public void ChangeUIState(GameMode newMode)
    {
        var startUI = StartUI.Instance;
        var playUI = PlayUI.Instance;
        var resultUI = ResultUI.Instance;

        switch(newMode)
        {
            case GameMode.Start:
                startUI.UpdateUI(true);
                playUI.UpdateUI(false);
                resultUI.UpdateUI(false);
                break;
            case GameMode.Play:
                startUI.UpdateUI(false);
                playUI.UpdateUI(true);
                resultUI.UpdateUI(false);

                break;
            case GameMode.Result:
                startUI.UpdateUI(false);
                playUI.UpdateUI(false);
                resultUI.UpdateUI(true);

                break;
        }
    }
}
