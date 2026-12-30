using System.Collections.Generic;
using UnityEngine;

public class ChunkManager : MonoBehaviour
{
    public static ChunkManager instance;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            PopulateCoinPool();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    public bool startGame = false;
    public List<GameObject> Chunks = new();
    public List<GameObject> loadedChunks = new();
    public GameObject safeChunk;
    public int activeChunk = 5;

    public float chunksSpeed = 10.0f;
    public float jumpHieght = 0f;
    public float gravity = 0f;

    public float accelarate = 0.1f;
    public float maxChunkSpeed = 35f;
    public float chunkOffset = 50f;
    [Tooltip("Small overlap in meters between consecutive chunks to prevent hairline gaps under World Bend.")]
    public float chunkSeamOverlap = 0.08f;

    private readonly Dictionary<GameObject, Rigidbody> cachedChunkBodies = new();
    private float firstLoadedChunkZ;
    private float EffectiveChunkStep => Mathf.Max(1f, chunkOffset - chunkSeamOverlap);

    private float localChunkSpd = 0f;
    private float localAccelerate = 0f;

    public GameObject player;
    private void Start()
    {
        localChunkSpd = chunksSpeed;
        localAccelerate = accelarate;

        if (loadedChunks.Count <= 0)
        {
            LoadStartingChunks();
        }

        GameManager.instance.HideDeathMenu();
        GameManager.instance.ShowMainMenu();
    }
    public void MoveChunks()
    {
        ScoreManagerModified.instance.BeginRun();
        chunksSpeed = localChunkSpd;
        accelarate = localAccelerate;
        startGame = true;
    }

    public void NewRun()
    {
        player.transform.position = Vector3.zero;
        player.GetComponent<PlayerMovementModified>().Revive();
        for (int i = 0; i < loadedChunks.Count; i++)
        {
            Debug.Log($"Loaded chunks count {loadedChunks.Count} Chunks Count {Chunks.Count}");
            GameObject obj = loadedChunks[i];
            
            obj.GetComponent<ChunkParent>().HideChunk();
            obj.SetActive(false);
            Chunks.Add(obj);
            Debug.Log($" New! Loaded chunks count {loadedChunks.Count} Chunks Count {Chunks.Count}");
        }
        loadedChunks.Clear();
        LoadStartingChunks();

        BackgroundManager.instance.ResetSpawner();

        GameManager.instance.HideDeathMenu();
        GameManager.instance.ShowMainMenu();

        ScoreManagerModified.instance.NewGame();
        ScoreManagerModified.instance.currentScore.gameObject.SetActive(false);
    }

    private void LoadStartingChunks()
    {
        float step = EffectiveChunkStep;
        safeChunk.SetActive(true);
        Vector3 safePos = new Vector3(0f, 0f, 20f);
        safeChunk.transform.position = safePos;
        Rigidbody safeRb = GetCachedChunkBody(safeChunk);
        if (safeRb != null) safeRb.position = safePos;

        firstLoadedChunkZ = safePos.z + step;

        for (int i = 0; i < activeChunk + 1; i++)
        {
            if (Chunks.Count <= 0) break;

            int indx = Random.Range(0, Chunks.Count);
            GameObject obj = Chunks[indx];
            Vector3 spawnPos = new Vector3(0f, 0f, firstLoadedChunkZ + i * step);

            loadedChunks.Add(obj);
            obj.SetActive(true);
            obj.transform.position = spawnPos;
            Rigidbody chunkRb = GetCachedChunkBody(obj);
            if (chunkRb != null) chunkRb.position = spawnPos;

            Chunks.RemoveAt(indx);
            obj.GetComponent<ChunkParent>().ActivateChunk();
        }
    }

    private void FixedUpdate()
    {
        // --- TOGGLE: Comment NEW and uncomment ORIGINAL to revert ---
        FixedUpdate_New();
        // FixedUpdate_Original();
    }

    // [NEW] Uses Time.fixedDeltaTime, speed cap, locked seamless chunk spacing, and cached Rigidbodies
    private void FixedUpdate_New()
    {
        if (!startGame) return;

        chunksSpeed += accelarate * Time.fixedDeltaTime;
        if (maxChunkSpeed > 0f && chunksSpeed > maxChunkSpeed)
            chunksSpeed = maxChunkSpeed;

        float movement = chunksSpeed * Time.fixedDeltaTime;
        float step = EffectiveChunkStep;

        ScoreManagerModified.instance.UpdateScore(Mathf.RoundToInt(movement * 10));

        // Advance single authoritative anchor so consecutive chunks never drift or form gaps
        firstLoadedChunkZ -= movement;

        // Despawn oldest chunk(s) at the front of the queue once past -60
        while (loadedChunks.Count > 0 && firstLoadedChunkZ < -60f)
        {
            GameObject oldest = loadedChunks[0];
            oldest.GetComponent<ChunkParent>().HideChunk();
            oldest.SetActive(false);
            Chunks.Add(oldest);
            loadedChunks.RemoveAt(0);
            firstLoadedChunkZ += step;
        }

        // Spawn replacement chunk(s) locked exactly to the tail
        while (loadedChunks.Count < activeChunk + 1 && Chunks.Count > 0)
        {
            int indx = Random.Range(0, Chunks.Count);
            GameObject obj = Chunks[indx];
            Vector3 spawnPos = new Vector3(0f, 0f, firstLoadedChunkZ + loadedChunks.Count * step);

            loadedChunks.Add(obj);
            obj.SetActive(true);
            obj.transform.position = spawnPos;
            Rigidbody spawnRb = GetCachedChunkBody(obj);
            if (spawnRb != null) spawnRb.position = spawnPos;

            obj.GetComponent<ChunkParent>().ActivateChunk();
            Chunks.RemoveAt(indx);
        }

        // Keep safeChunk locked right behind loadedChunks[0] (zero 1-frame desync)
        if (safeChunk != null && safeChunk.activeSelf)
        {
            Vector3 safePos = new Vector3(0f, 0f, firstLoadedChunkZ - step);
            Rigidbody safeRb = GetCachedChunkBody(safeChunk);
            if (safeRb != null)
                safeRb.MovePosition(safePos);
            else
                safeChunk.transform.position = safePos;

            if (safePos.z < -60f)
            {
                safeChunk.SetActive(false);
            }
        }

        // Move every loaded chunk to its exact locked Z slot
        for (int i = 0; i < loadedChunks.Count; i++)
        {
            GameObject chunkObj = loadedChunks[i];
            Vector3 targetPos = new Vector3(0f, 0f, firstLoadedChunkZ + i * step);

            Rigidbody chunkRb = GetCachedChunkBody(chunkObj);
            if (chunkRb != null)
                chunkRb.MovePosition(targetPos);
            else
                chunkObj.transform.position = targetPos;
        }

        BackgroundManager.instance.Move(movement - 0.001f);
    }

    private Rigidbody GetCachedChunkBody(GameObject chunkObj)
    {
        if (!cachedChunkBodies.TryGetValue(chunkObj, out Rigidbody body))
        {
            body = chunkObj.GetComponent<Rigidbody>();
            cachedChunkBodies[chunkObj] = body;
        }
        return body;
    }

    // [ORIGINAL]
    private void FixedUpdate_Original()
    {
        if (!startGame) return;

        chunksSpeed += accelarate * Time.deltaTime;
        float movement = chunksSpeed * Time.fixedDeltaTime;

        //Debug.Log($" Chunk Add to score {movement}");
        ScoreManagerModified.instance.UpdateScore(Mathf.RoundToInt(movement * 10));

        if (loadedChunks.Count < activeChunk + 1)
        {
            if (Chunks.Count <= 0) return;

            int indx = Random.Range(0, Chunks.Count - 1);
            Debug.Log($"{indx}");
            GameObject obj = Chunks[indx];

            Vector3 lastActiveChPos = loadedChunks[loadedChunks.Count - 1].transform.position;
            loadedChunks.Add(obj);
            obj.SetActive(true);
            obj.transform.position = new Vector3(lastActiveChPos.x, lastActiveChPos.y, lastActiveChPos.z + chunkOffset);
            obj.GetComponent<ChunkParent>().ActivateChunk();
            Chunks.RemoveAt(indx);
        }
        if (safeChunk.activeSelf && safeChunk != null)
        {
            Vector3 pos = safeChunk.transform.position;
            pos.z -= movement;
            safeChunk.transform.position = pos;
            if (pos.z < -60)
            {
                safeChunk.SetActive(false);
            }
        }
        for (int i = 0; i < loadedChunks.Count; i++)
        {
            Vector3 pos = loadedChunks[i].transform.position;
            pos.z -= movement;
            loadedChunks[i].GetComponent<Rigidbody>().MovePosition(pos);
            if (pos.z < -60)
            {
                GameObject obj = loadedChunks[i];
                
                obj.GetComponent<ChunkParent>().HideChunk();
                obj.SetActive(false);
                Chunks.Add(obj);
                loadedChunks.RemoveAt(i);
            }
        }
        BackgroundManager.instance.Move(movement - 0.001f);
    }

    #region CreateCoinsForChunks
    public GameObject coinPrefab;
    public int initialPoolSize = 200;
    public float coinSpacing = 1.5f;
    [Header("Arch Coin Settings")]
    [Min(2f)] public float archLength = 14f;
    [Min(0.5f)] public float archPeakHeight = 2.4f;

    public List<GameObject> coinPool = new();
    public List<GameObject> activeCoins = new();

    private Dictionary<Transform, List<GameObject>> rentedBy = new();
    private Dictionary<GameObject, Transform> coinOwner = new();
    private Transform coinParent;

    public void PopulateCoinPool()
    {
        if (coinParent == null)
        {
            coinParent = new GameObject("CoinPool").transform;
            coinParent.SetParent(transform);
        }

        for (int i = 0; i < initialPoolSize; i++)
        {
            GameObject coin = Instantiate(coinPrefab, coinParent);
            coin.SetActive(false);
            coinPool.Add(coin);
        }
    }

    public void RentCoins(Transform owner, CoinStyle style, int count)
    {
        if (rentedBy.ContainsKey(owner))
            ReturnCoins(owner);

        int finalCount = Mathf.Max(1, count);
        List<GameObject> rented = new(finalCount);

        // Compensate for non-uniform parent scale (e.g. scaled bus prefabs with lossyScale=(1.5,1.5,2.0))
        // so coin spacing, arch length, and coin size stay consistent in world meters.
        Vector3 parentScale = owner.lossyScale;
        Vector3 invScale = new Vector3(
            Mathf.Abs(parentScale.x) > 0.001f ? 1f / parentScale.x : 1f,
            Mathf.Abs(parentScale.y) > 0.001f ? 1f / parentScale.y : 1f,
            Mathf.Abs(parentScale.z) > 0.001f ? 1f / parentScale.z : 1f
        );
        Vector3 baseCoinScale = coinPrefab != null ? coinPrefab.transform.localScale : Vector3.one;

        for (int i = 0; i < finalCount; i++)
        {
            GameObject coin = GetCoinFromPool();
            coin.transform.SetParent(owner, false);
            coin.transform.localRotation = Quaternion.identity;
            coin.transform.localScale = Vector3.Scale(baseCoinScale, invScale);

            Vector3 worldOffset = GetOffset(style, i, finalCount);
            coin.transform.localPosition = Vector3.Scale(worldOffset, invScale);
            coin.SetActive(true);

            activeCoins.Add(coin);
            rented.Add(coin);
            coinOwner[coin] = owner;
        }

        rentedBy[owner] = rented;
    }

    public void ReturnCoins(Transform owner)
    {
        if (!rentedBy.TryGetValue(owner, out List<GameObject> rented))
            return;

        Vector3 baseCoinScale = coinPrefab != null ? coinPrefab.transform.localScale : Vector3.one;
        foreach (GameObject coin in rented)
        {
            coin.SetActive(false);
            coin.transform.SetParent(coinParent, false);
            coin.transform.localScale = baseCoinScale;
            activeCoins.Remove(coin);
            coinOwner.Remove(coin);
            coinPool.Add(coin);
        }

        rentedBy.Remove(owner);
    }
    public void ReturnCoin(GameObject coin)
    {
        if (!coinOwner.TryGetValue(coin, out Transform owner))
            return;

        if (rentedBy.TryGetValue(owner, out List<GameObject> group))
        {
            group.Remove(coin);
            if (group.Count == 0)
                rentedBy.Remove(owner);
        }

        coinOwner.Remove(coin);
        activeCoins.Remove(coin);

        coin.SetActive(false);
        coin.transform.SetParent(coinParent, false);
        if (coinPrefab != null)
            coin.transform.localScale = coinPrefab.transform.localScale;
        coinPool.Add(coin);
    }
    private GameObject GetCoinFromPool()
    {
        if (coinPool.Count > 0)
        {
            int last = coinPool.Count - 1;
            GameObject coin = coinPool[last];
            coinPool.RemoveAt(last);
            return coin;
        }
        return Instantiate(coinPrefab, coinParent);
    }

    private Vector3 GetOffset(CoinStyle style, int index, int count)
    {
        switch (style)
        {
            case CoinStyle.Arch:
                {
                    // Full symmetric semicircle/parabola with bounded world-space length so it never stretches off chunks at high speed
                    float t = count > 1 ? index / (float)(count - 1) : 0.5f;
                    float z = t * archLength;
                    float peak = archPeakHeight > 0f ? archPeakHeight : Mathf.Max(2f, jumpHieght);
                    float y = 4f * peak * t * (1f - t);

                    return new Vector3(0f, y, z);
                }
            default:
                {
                    float z = index * coinSpacing;
                    return new Vector3(0f, 0f, z);
                }
        }
    }
    #endregion
}
