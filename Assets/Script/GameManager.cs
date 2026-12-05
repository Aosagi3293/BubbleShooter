using UnityEngine;

public enum GameMode
{
    None,
    Start,
    Play,
    Result
}

public enum PlayMode
{
    None,
    Start,
    MapUpdate,
    Shoot,
    End
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance {get; private set;}

    public GameMode gameMode;
    public PlayMode playMode;

    public int shootCount;
    private const int shootCountLimit = 2;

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

    private void Start()
    {
        ChangeGameMode(GameMode.Start);
    }

    private void Reset()
    {
        gameMode = GameMode.Start;
        playMode = PlayMode.None;

        shootCount = shootCountLimit;

        // UIの表示を切り替える
        UIManager.Instance.ChangeUIState(gameMode);
    }

    public void ChangeGameMode(GameMode newMode)
    {
        gameMode = newMode;

        switch(gameMode)
        {
            case GameMode.Start:
                // スタート
                SoundManager.Instance?.StopGameOverSound();
                Reset();
                ScoreManager.Instance.ResetScore();
                MapManager.Instance?.ClearBubbleGrid();

            break;

            case GameMode.Play:
                // プレイ
                SoundManager.Instance?.StopGameOverSound();
                // 新しいゲーム開始時に前回の進行状態を持ち越さない。
                shootCount = shootCountLimit;
                ScoreManager.Instance?.ResetScore();
                MapManager.Instance?.SetOutlineVisible(true);
                ChangePlayMode(PlayMode.Start);
            
            break;

            case GameMode.Result:
                // リザルト
                ChangePlayMode(PlayMode.None);
                MapManager.Instance?.ClearBubbleGrid();
                // 次弾が残らないようにリザルトの時点でリセット
                ShootBubbleManager.Instance?.ResetShooter();
                // ゲームオーバー時のサウンド
                SoundManager.Instance.GameOverSound();

            break;
        }

        // UIの表示を切り替える
        UIManager.Instance.ChangeUIState(gameMode);
    }

    public void ChangePlayMode(PlayMode newMode)
    {
        playMode = newMode;

        switch(playMode)
        {
            // 初期生成
            case PlayMode.Start:
                MapManager.Instance.CreateBubbleGrid();

            break;

            // マップの更新
            case PlayMode.MapUpdate:
                // 発射回数をカウント
                shootCount--;

                // マップ内のバブルを一段下げる
                if(shootCount == 0)
                {
                    MapManager.Instance.LowerBubbleGrid();
                    shootCount = shootCountLimit;
                }

                // 盤面下降でリザルトになったら、発射状態へ進まない
                if (gameMode == GameMode.Play)
                {
                    ChangePlayMode(PlayMode.Shoot);
                }
            
            break;

            // プレイヤーのショット
            case PlayMode.Shoot:
                if (gameMode != GameMode.Play ||
                playMode != PlayMode.Shoot)
                {
                    return;
                }

                // バブルの降下までの残り発射回数をUIに反映
                PlayUI.Instance.UpdateShootCount(shootCount);
            
                // 発射用のバブルの作成
                ShootBubbleManager.Instance.CreateShootBubble();
            
            break;

            // 待機モード
            case PlayMode.None:
            
            break;
        }
    }

    // ゲームモードを返すメソッド
    public GameMode GetGameMode()
    {
        return gameMode;
    }

    // プレイモードを返すメソッド
    public PlayMode SetPlayMode()
    {
        return playMode;
    }
}
