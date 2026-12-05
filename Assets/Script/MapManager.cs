using UnityEngine;
using System;
using BubbleColor;
using BubbleState;
using System.Linq;
using System.Collections.Generic;
using Random = UnityEngine.Random;

namespace BubbleColor
{
    public enum BubbleType
    {
        None, Red, Blue, Yellow, Green
    }
}

namespace BubbleState
{
    [Serializable]
    public class BubbleCell
    {
        public GameObject bubbleObject;
        public bool hasBubble;
        public BubbleType bubbleType;
    }
}

public class MapManager : MonoBehaviour
{
    public static MapManager Instance {get; private set;}

    [SerializeField] private BubbleCell[,] cells;

    // 連鎖削除のためのリスト
    private List<BubbleCell> removeBubble = new List<BubbleCell>();
    private HashSet<BubbleCell> connectedBubbles;

    public GameObject bubble;
    private int rows = 15;
    private int cols = 11;
    // 1段下げるたびに、10マス行と11マス行の並びを反転する
    private int rowParityOffset;
    public float bubbleSize = 0.4f;
    private float startSettingRows = 7;

    // 再スタート時も同じアウトラインを使い回す
    private GameObject outlineObject;

    private GameManager gameManager;

    private float posX = 0;
    private float posY = 0;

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

        cells = new BubbleCell[rows, cols];

        for(int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                cells[y, x] = new BubbleCell();
            }
        }

        gameManager = GameManager.Instance;
    }

    // グリッドの作成。2回目以降は既存セルのGameObjectを再利用
    public void CreateBubbleGrid()
    {
        // Awakeの実行順に依存しないよう、生成時に取得し直す
        gameManager = GameManager.Instance;
        rowParityOffset = 0;
        float centerX = (cols - 1) * bubbleSize / 2f;
        float offsetY = 4 * bubbleSize;

        for (int y = 0; y < rows; y++)
        {
            // 全行11個生成する
            for (int x = 0; x < cols; x++)
            {
                float offsetX = IsOddRow(y)
                    ? bubbleSize * 0.5f
                    : 0f;

                posX = x * bubbleSize + offsetX - centerX;
                posY = y * bubbleSize - offsetY;

                CreateBubble(x, y);
            }
        }

        // 全バブル生成後に隣接情報を設定
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                CheckNeighbors(x, y);
            }
        }

        // アウトラインの生成
        CreateOutLine(offsetY);
        SetOutlineVisible(true);

        if(gameManager.SetPlayMode() == PlayMode.Start)
        {
            // 次弾のバブルのマスを作成
            ShootBubbleManager.Instance.CreateNextBubble();

            gameManager.ChangePlayMode(PlayMode.Shoot);
        }
    }

    // Start／Result用にグリッドの状態を空にしてセルのGameObjectは再利用
    public void ClearBubbleGrid()
    {
        if (cells == null) return;

        removeBubble.Clear();
        connectedBubbles?.Clear();

        foreach (BubbleCell cell in cells)
        {
            cell.hasBubble = false;
            cell.bubbleType = BubbleType.None;

            if (cell.bubbleObject == null) continue;

            BubbleController controller = cell.bubbleObject.GetComponent<BubbleController>();
            if (controller == null) continue;

            controller.SetBubbleType(BubbleType.None);
            controller.SetHasBubble(false);
            controller.SetNeighbors(new bool[6]);
        }

        SetOutlineVisible(false);
    }

    // アウトラインをゲーム画面の状態に合わせて表示／非表示
    public void SetOutlineVisible(bool isVisible)
    {
        if (outlineObject != null)
        {
            outlineObject.SetActive(isVisible);
        }
    }

    // セルのGameObjectがなければ作成し、すでにあればデータと表示を初期化
    private void CreateBubble(int x, int y)
    {
        GameObject cellObject = cells[y, x].bubbleObject;
        if (cellObject == null)
        {
            cellObject = Instantiate(
                bubble,
                new Vector3(posX, posY, 0f),
                Quaternion.identity
            );

            // 新規作成時だけプレハブの元サイズに倍率を掛ける
            cellObject.transform.localScale *= bubbleSize;
            cells[y, x].bubbleObject = cellObject;
        }
        else
        {
            // 再スタート時は位置を初期位置へ戻して再利用
            cellObject.transform.position = new Vector3(posX, posY, 0f);
        }

        // 盤面上のバブルは動かさず、接触判定の基準として使う。
        Rigidbody2D body = cellObject.GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.bodyType = RigidbodyType2D.Static;
            if (body.bodyType != RigidbodyType2D.Static)
            {
                body.linearVelocity = Vector2.zero;
            }
        }

        // このマスが有効か判定
        bool isValid = IsValidCell(x, y);

        // 有効なマスだけ色を決定
        BubbleType type = isValid
            ? DecideInitialBubbleColor(x, y)
            : BubbleType.None;

        // MapManager側に情報を格納
        cells[y, x].hasBubble = isValid;
        cells[y, x].bubbleType = type;

        // BubbleController側にも情報を渡す
        BubbleController controller =
            cellObject.GetComponent<BubbleController>();

        if (controller != null)
        {
            controller.Initialize(x, y, type, isValid);
        }
    }

    // アウトラインの生成
    private void CreateOutLine(float offsetY)
    {
        if (outlineObject == null)
        {
            outlineObject = new GameObject("OutLine");
        }
        // y = 0 と y = 1 の中間地点に設定
        float lineY = -offsetY + bubbleSize * 0.5f;
        outlineObject.transform.position = new Vector2(0, lineY);

        SpriteRenderer sr = outlineObject.GetComponent<SpriteRenderer>();
        if (sr == null) sr = outlineObject.AddComponent<SpriteRenderer>();

        if (sr.sprite == null)
        {
            Texture2D tex = Texture2D.whiteTexture;
            sr.sprite = Sprite.Create(
                tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 1f
            );
        }
    
        // 半透明にテクスチャを更新
        sr.color = new Color(1f, 1f, 1f, 0.5f);

        // ラインのサイズ変更
        outlineObject.transform.localScale = new Vector3(1.2f, 0.03f, 1f);
    }

    // バブルの色を決定
    private BubbleType DecideInitialBubbleColor(int x, int y)
    {
        // 使用可能な色
        List<BubbleType> availableColors = GetAvailableColors();

        if (availableColors.Count == 0)
            return BubbleType.None;

        // 生成済みの隣接バブルを取得
        List<BubbleCell> validNeighbors = GetInitialNeighbors(x, y);

        // 連結抽選
        float linkChance = 0.4f;

        if (validNeighbors.Count > 0 && Random.value < linkChance)
        {
            return DecideLinkedColor(validNeighbors);
        }

        // 通常抽選
        return availableColors[
            Random.Range(0, availableColors.Count)
        ];
    }

    // 使用可能な色の作成
    public List<BubbleType> GetAvailableColors()
    {
        List<BubbleType> colors = new List<BubbleType>();

        // 初期配置設定なら「赤」「青」「黄色」「緑」の四色
        if (gameManager.SetPlayMode() == PlayMode.Start || 
        gameManager.SetPlayMode() == PlayMode.Shoot ||
        gameManager.SetPlayMode() == PlayMode.MapUpdate)
        {
            colors.Add(BubbleType.Red);
            colors.Add(BubbleType.Blue);
            colors.Add(BubbleType.Yellow);
            colors.Add(BubbleType.Green);
        }

        return colors;
    }

    // 生成済みの隣接バブルを取得
    private List<BubbleCell> GetInitialNeighbors(int x, int y)
    {
        // 下の行の左右「左下」「右下」、同列の１つ前「左」の三つ
        List<BubbleCell> neighbors = new List<BubbleCell>();

        // 左
        AddNeighbor(neighbors, x - 1, y);

        // 下の行
        if (!IsOddRow(y))
        {
            // 偶数行
            AddNeighbor(neighbors, x - 1, y - 1);
            AddNeighbor(neighbors, x, y - 1);
        }
        else
        {
            // 奇数行
            AddNeighbor(neighbors, x, y - 1);
            AddNeighbor(neighbors, x + 1, y - 1);
        }

        return neighbors;
    }

    // バブルを消す（非表示の待機状態にする）
    public void RemoveBubble(int x, int y)
    {
        if (!HasBubble(x, y)) return;

        cells[y, x].hasBubble = false;
        cells[y, x].bubbleType = BubbleType.None;

        BubbleController controller =
            cells[y, x].bubbleObject.GetComponent<BubbleController>();

        if (controller != null)
        {
            controller.SetBubbleType(BubbleType.None);
            controller.SetHasBubble(false);
        }
    }

    // 発射バブルを、接触した盤面バブルの隣にある最寄りの空きセルへ配置する
    public bool TryPlaceShotBubble(BubbleController shot, BubbleController hitBubble)
    {
        if (shot == null || hitBubble == null) return false;

        int x = hitBubble.gridX;
        int y = hitBubble.gridY;
        bool isOdd = IsOddRow(y);

        Vector2Int[] adjacentCells =
        {
            new Vector2Int(isOdd ? x + 1 : x, y - 1), // 右上
            new Vector2Int(x + 1, y),                 // 右
            new Vector2Int(isOdd ? x + 1 : x, y + 1), // 右下
            new Vector2Int(isOdd ? x : x - 1, y + 1), // 左下
            new Vector2Int(x - 1, y),                 // 左
            new Vector2Int(isOdd ? x : x - 1, y - 1)  // 左上
        };

        Vector2Int bestCell = new Vector2Int(-1, -1);
        float bestDistance = float.PositiveInfinity;
        Vector2 shotPosition = shot.transform.position;

        foreach (Vector2Int candidate in adjacentCells)
        {
            int candidateX = candidate.x;
            int candidateY = candidate.y;

            if (!IsValidCell(candidateX, candidateY)) continue; // 盤面の外なら無視
            if (cells[candidateY, candidateX].hasBubble) continue;  // 既にバブルがあれば無視

            // 飛んできたバブルとの距離を測って、一番近いマス（bestCell）を記録する
            Vector2 candidatePosition = cells[candidateY, candidateX].bubbleObject.transform.position;
            float distance = (candidatePosition - shotPosition).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestCell = candidate;
            }
        }

        if (bestCell.x < 0) return false;

        return PlaceShotBubbleInCell(shot, bestCell.x, bestCell.y);
    }

    // 天井に到達した発射バブルを、最上段の最寄りの空きセルへ配置する
    public bool TryPlaceShotBubbleAtCeiling(BubbleController shot)
    {
        if (shot == null) return false;

        int topY = rows - 1;
        int bestX = -1;
        float bestDistance = float.PositiveInfinity;
        Vector2 shotPosition = shot.transform.position;

        for (int x = 0; x < cols; x++)
        {
            if (!IsValidCell(x, topY) || cells[topY, x].hasBubble) continue;

            Vector2 cellPosition = cells[topY, x].bubbleObject.transform.position;
            float distance = (cellPosition - shotPosition).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestX = x;
            }
        }

        if (bestX < 0) return false;
        return PlaceShotBubbleInCell(shot, bestX, topY);
    }

    // グリッド最上段の上端をワールド座標で返す
    public float GetCeilingContactY()
    {
        int topY = rows - 1;
        GameObject topCellObject = cells[topY, 0].bubbleObject;
        if (topCellObject == null) return float.PositiveInfinity;

        SpriteRenderer renderer = topCellObject.GetComponent<SpriteRenderer>();
        float radius = renderer != null ? renderer.bounds.extents.y : bubbleSize * 0.5f;
        return topCellObject.transform.position.y + radius;
    }

    // 発射バブルの情報を既存グリッドオブジェクトへ反映する共通処理
    private bool PlaceShotBubbleInCell(BubbleController shot, int placeX, int placeY)
    {
        if (shot == null || !IsValidCell(placeX, placeY) || cells[placeY, placeX].hasBubble)
            return false;

        GameObject shotObject = shot.gameObject;
        GameObject gridObject = cells[placeY, placeX].bubbleObject;
        BubbleController gridBubble = gridObject != null
            ? gridObject.GetComponent<BubbleController>()
            : null;

        if (gridBubble == null)
        {
            Debug.LogError($"配置先のグリッドバブルが見つかりません: ({placeX}, {placeY})");
            return false;
        }

        // 発射オブジェクトを盤面へ移す代わりに、初期生成済みのセルを再利用
        cells[placeY, placeX].hasBubble = true;
        cells[placeY, placeX].bubbleType = shot.type;
        gridBubble.SetBubbleType(shot.type);
        gridBubble.SetHasBubble(true);

        // 発射バブルは役目を終えたので削除する。
        Destroy(shotObject);

        // 盤面全体の隣接情報を更新
        UpdateAllNeighbors();

        // 連鎖削除の判定と削除処理
        CheckAndRemoveBubble(placeX, placeY);

        return true;
    }

    // バブルの連鎖削除の判定と削除処理
    private void CheckAndRemoveBubble(int x, int y)
    {
        removeBubble.Clear();

        if (!IsValidCell(x, y) || !cells[y, x].hasBubble) return;

        BubbleType targetType = cells[y, x].bubbleType;
        if (targetType == BubbleType.None) return;

        // 着弾したバブルをリストに登録
        removeBubble.Add(cells[y, x]);

        // 連結している同色バブルを探索してリストに追加
        for (int listIndex = 0; listIndex < removeBubble.Count; listIndex++)
        {
            BubbleCell currentCell = removeBubble[listIndex];
            BubbleController currentController =
                currentCell.bubbleObject.GetComponent<BubbleController>();
            if (currentController == null) continue;

            int currentX = currentController.gridX;
            int currentY = currentController.gridY;

            for (int direction = 0; direction < 6; direction++)
            {
                Vector2Int position = GetNeighborPosition(currentX, currentY, direction);
                int neighborX = position.x;
                int neighborY = position.y;

                // 配列を参照する前に、盤面内かどうかを確認する
                if (!IsValidCell(neighborX, neighborY)) continue;

                BubbleCell neighborCell = cells[neighborY, neighborX];
                if (!neighborCell.hasBubble || neighborCell.bubbleType != targetType) continue;

                // 既に登録したセルは追加しないため、探索は有限回で終了する
                if (removeBubble.Contains(neighborCell)) continue;

                removeBubble.Add(neighborCell);
            }
        }

        if (removeBubble.Count >= 3)
        {
            int matchedCount = removeBubble.Count;

            // 連結した同色バブルが3個以上なら消去する
            RemoveBubblesIfNeeded(removeBubble);

            // バブルの消去用サウンド
            SoundManager.Instance.PopSound();

            // 削除後、切り離されたバブルを落下（削除）させる
            int isolatedCount = RemoveDisconnectedBubbles();

            ScoreManager score = ScoreManager.Instance;
            score.countSameColor = matchedCount;
            score.countIsolated = isolatedCount;
            score.combo++;
            score.AddScore();

            // 消去後の盤面全体の隣接情報を更新する
            UpdateAllNeighbors();
        }
        else
        {
            // 連結が3個未満なら、コンボ数をリセットする
            ScoreManager score = ScoreManager.Instance;
            score.combo = 1;
        }

        // 着弾・同色消去・切り離し処理がすべて終わってから盤面全体を判定する。
        CheckGameOverAfterBoardUpdate();
    }

    // CheckNeighborsと同じ順序で、隣接セルの座標を返す
    private Vector2Int GetNeighborPosition(int x, int y, int direction)
    {
        bool isOdd = IsOddRow(y);

        switch (direction)
        {
            case 0: return new Vector2Int(isOdd ? x + 1 : x, y - 1); // 右上
            case 1: return new Vector2Int(x + 1, y);                 // 右
            case 2: return new Vector2Int(isOdd ? x + 1 : x, y + 1); // 右下
            case 3: return new Vector2Int(isOdd ? x : x - 1, y + 1); // 左下
            case 4: return new Vector2Int(x - 1, y);                 // 左
            case 5: return new Vector2Int(isOdd ? x : x - 1, y - 1); // 左上
            default: return new Vector2Int(x, y);
        }
    }

    // リストの要素が３つ以上ならセルの中身をリセット（削除）
    private void RemoveBubblesIfNeeded(List<BubbleCell> bubbleList)
    {
        foreach (BubbleCell cell in bubbleList)
        {
            cell.hasBubble = false;
            cell.bubbleType = BubbleType.None;

            BubbleController cellController = 
                cell.bubbleObject.GetComponent<BubbleController>();

            if(cellController != null)
            {
                cellController.SetBubbleType(BubbleType.None);
                cellController.SetHasBubble(false);
            }
        }
    }

    // 切り離されたバブルを削除
    private int RemoveDisconnectedBubbles()
    {
        // 盤面上部から接続されているバブルを探索
        connectedBubbles = new HashSet<BubbleCell>();

        int topY = rows - 1;

        for (int x = 0; x < cols; x++)
        {
            if (HasBubble(x, topY))
            {
                connectedBubbles.Add(cells[topY, x]);
                ExploreConnectedBubbles(x, topY, connectedBubbles);
            }
        }

        int isolatedBubbles = 0;

        // 接続されていないバブルを削除
        foreach (BubbleCell cell in cells)
        {
            if (cell.hasBubble && !connectedBubbles.Contains(cell))
            {
                cell.hasBubble = false;
                cell.bubbleType = BubbleType.None;

                BubbleController cellController = 
                cell.bubbleObject.GetComponent<BubbleController>();

                if(cellController != null)
                {
                    cellController.SetBubbleType(BubbleType.None);
                    cellController.SetHasBubble(false);

                    isolatedBubbles++;
                }
            }
        }

        // 盤面全体の更新
        UpdateAllNeighbors();

        return isolatedBubbles;
    }

    // バブルを一段下げ、新しい行を最上段に追加
    // 発射回数などの条件から呼び出す
    public void LowerBubbleGrid()
    {
        if (gameManager == null) gameManager = GameManager.Instance;
        if (cells == null || cells[0, 0] == null || cells[0, 0].bubbleObject == null ||
            gameManager == null || gameManager.GetGameMode() != GameMode.Play)
            return;

        // 移動途中に元データを上書きしないよう、先に盤面状態を保存する。
        bool[,] shiftedHasBubble = new bool[rows, cols];
        BubbleType[,] shiftedTypes = new BubbleType[rows, cols];

        for (int sourceY = 1; sourceY < rows; sourceY++)
        {
            int destinationY = sourceY - 1;
            for (int x = 0; x < cols; x++)
            {
                if (!IsValidCell(x, sourceY)) continue;

                shiftedHasBubble[destinationY, x] = cells[sourceY, x].hasBubble;
                shiftedTypes[destinationY, x] = cells[sourceY, x].bubbleType;
            }
        }

        // y座標が1つ変わるため、奇数行・偶数行の並びも反転する。
        rowParityOffset = 1 - rowParityOffset;

        float centerX = (cols - 1) * bubbleSize / 2f;
        float offsetY = 4f * bubbleSize;
        int topY = rows - 1;

        // セルの表示位置と内容を新しい行・列配置へ反映する。
        for (int y = 0; y < rows; y++)
        {
            float offsetX = IsOddRow(y) ? bubbleSize * 0.5f : 0f;

            for (int x = 0; x < cols; x++)
            {
                bool isValid = IsValidCell(x, y);
                bool hasBubble = isValid && y < topY && shiftedHasBubble[y, x];
                BubbleType type = hasBubble ? shiftedTypes[y, x] : BubbleType.None;

                cells[y, x].hasBubble = hasBubble;
                cells[y, x].bubbleType = type;

                GameObject cellObject = cells[y, x].bubbleObject;
                if (cellObject == null) continue;

                cellObject.transform.position = new Vector3(
                    x * bubbleSize + offsetX - centerX,
                    y * bubbleSize - offsetY,
                    0f
                );

                BubbleController controller = cellObject.GetComponent<BubbleController>();
                if (controller != null)
                {
                    controller.Initialize(x, y, type, hasBubble);
                }
            }
        }

        // 空いた最上段に、現在の行幅（10個または11個）で新しいバブル列を作る。
        for (int x = 0; x < cols; x++)
        {
            if (!IsValidCell(x, topY)) continue;

            BubbleType type = DecideInitialBubbleColor(x, topY);
            cells[topY, x].hasBubble = true;
            cells[topY, x].bubbleType = type;

            BubbleController controller =
                cells[topY, x].bubbleObject.GetComponent<BubbleController>();
            if (controller != null)
            {
                controller.Initialize(x, topY, type, true);
            }
        }

        // 盤面の更新後に一度だけ隣接情報を再計算する。
        UpdateAllNeighbors();

        // 下降・新しい行の生成・隣接情報の更新がすべて終わってから判定する。
        CheckGameOverAfterBoardUpdate();
    }

    // 最下段にバブルが残っているか、盤面更新後に一度だけ確認
    private void CheckGameOverAfterBoardUpdate()
    {
        if (gameManager == null) gameManager = GameManager.Instance;
        if (gameManager == null || gameManager.GetGameMode() != GameMode.Play) return;

        int bottomY = 0;
        for (int x = 0; x < cols; x++)
        {
            if (IsValidCell(x, bottomY) && cells[bottomY, x].hasBubble)
            {
                gameManager.ChangeGameMode(GameMode.Result);
                return;
            }
        }
    }

    // 指定列の奇数/偶数判別
    private bool IsOddRow(int y)
    {
        return (y + rowParityOffset) % 2 != 0;
    }

    // 再帰的に接続されているバブルを探索
    private void ExploreConnectedBubbles(int x, int y, HashSet<BubbleCell> connectedBubbles)
    {
        for(int direction = 0; direction < 6; direction++)
        {
            Vector2Int neighborPos = GetNeighborPosition(x, y, direction);
            int neighborX = neighborPos.x;
            int neighborY = neighborPos.y;

            if(!IsValidCell(neighborX, neighborY)) continue;

            BubbleCell neighborCell = cells[neighborY, neighborX];

            if(neighborCell.hasBubble && !connectedBubbles.Contains(neighborCell))
            {
                // 接続されているバブルを記録
                connectedBubbles.Add(neighborCell);
                ExploreConnectedBubbles(neighborX, neighborY, connectedBubbles);
            }
        }
    }

    // グリッド全体の隣接情報を更新
    private void UpdateAllNeighbors()
    {
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                CheckNeighbors(x, y);
            }
        }
    }

    // 隣接バブルを追加
    private void AddNeighbor(List<BubbleCell> neighbors, int x, int y)
    {
        BubbleCell cell = GetBubbleData(x, y);

        if (cell != null && cell.bubbleType != BubbleType.None)
        {
            neighbors.Add(cell);
        }
    }

    // 隣接バブルの色を重み付け抽選
    private BubbleType DecideLinkedColor(List<BubbleCell> neighbors)
    {
        Dictionary<BubbleType, int> weights =
            new Dictionary<BubbleType, int>();

        // 色ごとの個数を集計
        foreach (BubbleCell cell in neighbors)
        {
            BubbleType type = cell.bubbleType;

            if (!weights.ContainsKey(type))
            {
                weights.Add(type, 0);
            }

            weights[type]++;
        }

        // 重みの合計
        int totalWeight = weights.Values.Sum();

        // ランダム抽選
        int randomValue = Random.Range(0, totalWeight);

        foreach (var pair in weights)
        {
            randomValue -= pair.Value;

            if (randomValue < 0)
            {
                return pair.Key;
            }
        }

        return BubbleType.None;
    }

    // バブルが有効かどうか
    private bool HasBubble(int x, int y)
    {
        if (!IsValidCell(x, y)) return false;

        return cells[y, x].hasBubble;
    }

    // グリッドとして使用できるマスか判定
    private bool IsValidCell(int x, int y)
    {
        if (x < 0 || x >= cols || y < 0 || y >= rows)
            return false;

        var emptyRows = rows - startSettingRows;

        if(gameManager.SetPlayMode() == PlayMode.Start && y < emptyRows)
            return false;

        // 偶数行は11マス、奇数行は10マス
        return !IsOddRow(y) || x < cols - 1;
    }

    // バブルデータを返す
    private BubbleCell GetBubbleData(int x, int y)
    {
        if(!HasBubble(x, y))
            return null;

        return cells[y, x];
    }

    // 周辺グリッドの状態検索
    public void CheckNeighbors(int x, int y)
    {
        if (!HasBubble(x, y)) return;

        bool isOdd = IsOddRow(y);

        bool[] results =
        {
            HasBubble(isOdd ? x + 1 : x, y - 1),    // 右上
            HasBubble(x + 1, y),                    // 右
            HasBubble(isOdd ? x + 1 : x, y + 1),    // 右下
            HasBubble(isOdd ? x : x - 1, y + 1),    // 左下
            HasBubble(x - 1, y),                    // 左
            HasBubble(isOdd ? x : x - 1, y - 1)     // 左上
        };

        BubbleController controller =
            cells[y, x].bubbleObject.GetComponent<BubbleController>();

        if (controller != null)
        {
            controller.SetNeighbors(results);
        }
    }
}
