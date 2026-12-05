using UnityEngine;
using BubbleColor;

public class BubbleController : MonoBehaviour
{
    // グリッド座標
    public int gridX;
    public int gridY;

    // 自身の状態
    public BubbleType type = BubbleType.None;
    public bool hasBubble = true;

    public bool[] neighbors = new bool[6];

    // SpriteRenderer コンポーネント参照
    private SpriteRenderer spriteRenderer;
    private Collider2D bubbleCollider;

    private void Awake()
    {
        // コンポーネント取得
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer == null)
        {
            Debug.LogError("SpriteRenderer がアタッチされていません: " + gameObject.name);
        }

        // バブル同士の接触判定用
        if (GetComponent<Collider2D>() == null)
        {
            CircleCollider2D circle = gameObject.AddComponent<CircleCollider2D>();
            circle.radius = 0.5f;
        }
        bubbleCollider = GetComponent<Collider2D>();
    }

    // 飛んできたバブルが、別のバブルにぶつかった瞬間を検知する
    private void OnCollisionEnter2D(Collision2D collision)
    {
        BubbleController otherBubble = collision.collider.GetComponent<BubbleController>();
        if (otherBubble == null) return;

        // 接地用のサウンド
        SoundManager.Instance.StickingSound();

        ShootBubbleManager.Instance?.OnBubbleCollision(this, otherBubble);
    }

    // 初期化
    public void Initialize(int x, int y, BubbleType _type, bool _hasBubble)
    {
        gridX = x;
        gridY = y;

        type = _type;
        hasBubble = _hasBubble;

        neighbors = new bool[6];

        name = $"Bubble ({x}, {y})";

        UpdateBubbleVisibility();
    }

    // 色の変更
    public void SetBubbleType(BubbleType _type)
    {
        type = _type;
    }

    // 存在状態の変更
    public void SetHasBubble(bool value)
    {
        hasBubble = value;
        UpdateBubbleVisibility();
    }

    // バブルの表示切替
    public void UpdateBubbleVisibility()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = hasBubble;
        }
        if (bubbleCollider != null)
        {
            bubbleCollider.enabled = hasBubble;
        }

        ChangeBubbleColor();
    }

    // 周辺グリッドの状態を受け取る
    public void SetNeighbors(bool[] values)
    {
        if (values == null || values.Length != 6)
        {
            Debug.LogError("隣接状態は6個必要です。");
            return;
        }

        neighbors = (bool[])values.Clone();
    }

    // バブルの色の変更
    public void ChangeBubbleColor()
    {
        switch(type)
        {
            case BubbleType.None:

                break;
            case BubbleType.Red:
                spriteRenderer.color = Color.red;

                break;
            case BubbleType.Blue:
                spriteRenderer.color = Color.blue;

                break;
            case BubbleType.Yellow:
                spriteRenderer.color = Color.yellow;

                break;
            case BubbleType.Green:
                spriteRenderer.color = Color.green;

                break;
        }
    }

}

