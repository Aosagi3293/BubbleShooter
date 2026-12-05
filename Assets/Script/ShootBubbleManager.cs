using UnityEngine;
using BubbleColor;
using UnityEngine.InputSystem;
using System.Collections.Generic;

[RequireComponent(typeof(LineRenderer))]
public class ShootBubbleManager : MonoBehaviour
{
    public static ShootBubbleManager Instance { get; private set; }

    [SerializeField] private GameObject bubblePrefab;    // バブルプレハブ

    private GameObject shootBubble;
    private Vector3 bubblePos = new Vector3(0f, -3f, 0f);
    private float bubbleSize;         // 倍率調整

    private GameObject nextBubble;
    private Vector3 nextBubblePos = new Vector3(-1f, -3.5f, 0f);
    private float nextBubbleSize;     // 次弾の倍率調整
    private float scalingFactor = 0.7f;
    private BubbleType nextColor;

    private Rigidbody2D flyingBubble;
    private float flyingBubbleRadius; // 発射時に計算しておく半径
    private float flyingBubbleRadiusY;

    private float shootSpeed = 10f;   // 速度調整

    [Header("軌道予測線")]
    [SerializeField] private float trajectoryLineLength = 0.65f;
    [SerializeField] private float trajectoryLineWidth = 0.035f;
    [SerializeField, Range(0f, 1f)] private float trajectoryStartAlpha = 0.65f;

    private LineRenderer trajectoryLine;
    private Material trajectoryLineMaterial;

    private float leftWallX = -2.2f;  // 反射座標
    private float rightWallX = 2.2f;  // 反射座標

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        SetupTrajectoryLine();
    }

    // 短い線を作成し、発射バブル側から先端に向けて透明にする
    private void SetupTrajectoryLine()
    {
        trajectoryLine = GetComponent<LineRenderer>();
        trajectoryLine.useWorldSpace = true;
        trajectoryLine.positionCount = 2;
        trajectoryLine.startWidth = trajectoryLineWidth;
        trajectoryLine.endWidth = trajectoryLineWidth;
        trajectoryLine.numCapVertices = 4;
        trajectoryLine.numCornerVertices = 4;
        trajectoryLine.sortingOrder = 5;
        trajectoryLine.enabled = false;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            trajectoryLineMaterial = new Material(shader);
            trajectoryLine.material = trajectoryLineMaterial;
        }

        Gradient fade = new Gradient();
        fade.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(trajectoryStartAlpha, 0f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        trajectoryLine.colorGradient = fade;
    }

    private void OnDestroy()
    {
        if (trajectoryLineMaterial != null)
        {
            Destroy(trajectoryLineMaterial);
        }
    }

    //　発射用のバブルの作成
    public void CreateShootBubble()
    {
        // バブルの倍率調整
        bubbleSize = MapManager.Instance.bubbleSize;

        shootBubble = Instantiate(
            bubblePrefab,
            bubblePos,
            Quaternion.identity
        );

        // プレハブの元サイズに対して倍率を掛ける
        shootBubble.transform.localScale *= bubbleSize;

        Rigidbody2D rb = shootBubble.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        // 色の設定
        BubbleController controller = shootBubble.GetComponent<BubbleController>();
        if(nextColor != BubbleType.None)
        {
            controller.type = nextColor;
        }
        else
        {
            Debug.Log("次弾のカラーが存在しません");
        }

        // バブルの色の更新
        controller.ChangeBubbleColor();

        // 次弾の用意
        ChoiceNextBubbleColor();
    }

    // 次弾の表示用マスの作成処理
    public void CreateNextBubble()
    {
        // バブルの倍率調整
        bubbleSize = MapManager.Instance.bubbleSize;
        // 次弾バブルの倍率調整
        nextBubbleSize = bubbleSize * scalingFactor;

        nextBubble = Instantiate(
            bubblePrefab,
            nextBubblePos,
            Quaternion.identity
        );

        // プレハブの元サイズに対して倍率を掛ける
        nextBubble.transform.localScale *= nextBubbleSize;

        Collider2D previewCollider = nextBubble.GetComponent<Collider2D>();
        if (previewCollider != null)
        {
            previewCollider.enabled = false;
        }

        ChoiceNextBubbleColor();
    }

    // 次弾のカラーの決定処理
    private void ChoiceNextBubbleColor()
    {
        // 使用可能な色
        List<BubbleType> colors = MapManager.Instance.GetAvailableColors();
        BubbleController controller = nextBubble.GetComponent<BubbleController>();

        if (colors.Count == 0)
        {
            controller.type = BubbleType.None;
        }
        else
        {
            controller.type = colors[Random.Range(0, colors.Count)];
            nextColor = controller.type;
        }

        // バブルの色の更新
        controller.ChangeBubbleColor();
    }

    // 再スタート時に前のショットと次弾表示を破棄し、参照を初期化する
    public void ResetShooter()
    {
        GameObject flyingObject = flyingBubble != null ? flyingBubble.gameObject : null;
        if (flyingObject != null) Destroy(flyingObject);
        if (shootBubble != null && shootBubble != flyingObject) Destroy(shootBubble);
        if (nextBubble != null) Destroy(nextBubble);

        shootBubble = null;
        flyingBubble = null;
        nextBubble = null;
        flyingBubbleRadius = 0f;
        flyingBubbleRadiusY = 0f;
        HideTrajectoryLine();
    }

    private void Update()
    {
        GameManager gameManager = GameManager.Instance;

        if (gameManager == null || gameManager.GetGameMode() != GameMode.Play ||
            gameManager.SetPlayMode() != PlayMode.Shoot)
        {
            HideTrajectoryLine();
            return;
        }

        UpdateTrajectoryLine();

        // マウスの左クリックを検知
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            BubbleShoot();
        }
    }

    // 発射可能な方向にだけ、発射バブルから短い予測線を表示する
    private void UpdateTrajectoryLine()
    {
        if (trajectoryLine == null || shootBubble == null || flyingBubble != null ||
            Mouse.current == null || Camera.main == null)
        {
            HideTrajectoryLine();
            return;
        }

        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);

        // 実際の発射と同じ条件。発射バブルより低い位置なら線を出さない
        if (mouseWorldPos.y <= bubblePos.y)
        {
            HideTrajectoryLine();
            return;
        }

        Vector2 direction = (Vector2)(mouseWorldPos - bubblePos);
        if (direction.sqrMagnitude < 0.0001f)
        {
            HideTrajectoryLine();
            return;
        }
        direction.Normalize();

        SpriteRenderer sprite = shootBubble.GetComponent<SpriteRenderer>();
        float bubbleRadius = sprite != null ? sprite.bounds.extents.x : bubbleSize * 0.5f;
        Vector2 lineStart = (Vector2)bubblePos + direction * bubbleRadius;
        Vector2 lineEnd = lineStart + direction * trajectoryLineLength;

        trajectoryLine.SetPosition(0, lineStart);
        trajectoryLine.SetPosition(1, lineEnd);
        trajectoryLine.enabled = true;
    }

    // 軌道予測線の表示
    private void HideTrajectoryLine()
    {
        if (trajectoryLine != null)
        {
            trajectoryLine.enabled = false;
        }
    }

    private void FixedUpdate()
    {
        if (flyingBubble == null) return;

        Vector2 position = flyingBubble.position;
        Vector2 velocity = flyingBubble.linearVelocity;
        bool isReflected = false;

        if (position.x - flyingBubbleRadius <= leftWallX && velocity.x < 0f)
        {
            position.x = leftWallX + flyingBubbleRadius;
            velocity.x = -velocity.x;
            isReflected = true;
        }
        else if (position.x + flyingBubbleRadius >= rightWallX && velocity.x > 0f)
        {
            position.x = rightWallX - flyingBubbleRadius;
            velocity.x = -velocity.x;
            isReflected = true;
        }

        // 壁に当たった時だけ位置補正と速度反転を適用
        if (isReflected)
        {
            flyingBubble.MovePosition(position);
            flyingBubble.linearVelocity = velocity;
        }

        // 発射バブルの上端が盤面の天井に到達したら、最上段へ配置する
        MapManager mapManager = MapManager.Instance;
        if (mapManager != null && velocity.y > 0f &&
            position.y + flyingBubbleRadiusY >= mapManager.GetCeilingContactY())
        {
            BubbleController shotController = flyingBubble.GetComponent<BubbleController>();
            if (shotController != null && mapManager.TryPlaceShotBubbleAtCeiling(shotController))
            {
                CompleteShot();
            }
            else
            {
                // 最上段に置ける場所がない場合は盤面を終了する
                GameObject unplacedBubble = flyingBubble.gameObject;
                flyingBubble = null;
                Destroy(unplacedBubble);

                if (GameManager.Instance != null)
                {
                    GameManager.Instance.ChangeGameMode(GameMode.Result);
                }
            }
        }
    }

    // バブルの色の変更
    public void OnBubbleCollision(BubbleController source, BubbleController target)
    {
        if (flyingBubble == null || source == null || target == null) return;
        if (source.GetComponent<Rigidbody2D>() != flyingBubble) return;

        if (MapManager.Instance.TryPlaceShotBubble(source, target))
        {
            CompleteShot();
        }
    }

    // 発射バブルの処理完了
    private void CompleteShot()
    {
        flyingBubble = null;

        if (GameManager.Instance != null &&
            GameManager.Instance.GetGameMode() == GameMode.Play)
        {
            GameManager.Instance.ChangePlayMode(PlayMode.MapUpdate);
        }
    }

    // バブルの発射
    private void BubbleShoot()
    {
        // 既に飛んでいるバブルがある場合は二重発射を防ぐ
        if (shootBubble == null || flyingBubble != null) return;

        // ワールド座標に変換
        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);
        
        // 2D空間に合わせる
        worldPos.z = 0f;

        // もし、クリック位置のy座標がバブルのy座標以下なら無視（下方向への発射防止）
        if (worldPos.y <= bubblePos.y) return;

        // ShootBubble からの方向を出す
        Vector2 direction = worldPos - bubblePos;

        // 計算した方向にバブルを一定速度で発射
        Rigidbody2D rb = shootBubble.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = direction.normalized * shootSpeed;

            flyingBubble = rb;

            var spriteRenderer = shootBubble.GetComponent<SpriteRenderer>();
            flyingBubbleRadius = (spriteRenderer != null) ? spriteRenderer.bounds.extents.x : 0f;
            flyingBubbleRadiusY = (spriteRenderer != null) ? spriteRenderer.bounds.extents.y : flyingBubbleRadius;
        }

        // バブルの発射時用のサウンド
        SoundManager.Instance.ShootSound();

        // 発射済みのバブルを再度操作しないよう参照を切る
        shootBubble = null;
        HideTrajectoryLine();
    }
}
