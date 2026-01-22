using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    [SerializeField] private CoinStackController stackController;
    [SerializeField] private CoinSlot slotPrefab;
    [SerializeField] private int colors = 4;
    [SerializeField] private int emptySlots = 2;
    [SerializeField] private int maxCoinsPerSlot = 4;
    [SerializeField] private Transform slotAnchorRoot;
    [SerializeField] private Text stageText;
    [SerializeField] private Button retryButton;

    private readonly List<CoinSlot> activeSlots = new List<CoinSlot>();
    private readonly List<Material> coinMaterials = new List<Material>();

    private void Awake()
    {
        if (stackController == null)
        {
            stackController = GetComponent<CoinStackController>();
        }

        EnsureEventSystem();
        Canvas canvas = EnsureCanvas();
        EnsureStageUI(canvas);

        if (slotAnchorRoot == null)
        {
            GameObject anchor = GameObject.Find("SlotAnchors");
            if (anchor != null)
            {
                slotAnchorRoot = anchor.transform;
            }
        }

        if (stageText == null)
        {
            Text[] texts = FindObjectsOfType<Text>();
            foreach (Text text in texts)
            {
                if (text.name.Contains("Stage"))
                {
                    stageText = text;
                    break;
                }
            }
        }

        if (retryButton == null)
        {
            Button[] buttons = FindObjectsOfType<Button>();
            foreach (Button button in buttons)
            {
                if (button.name.Contains("Retry"))
                {
                    retryButton = button;
                    break;
                }
            }
        }

        if (retryButton != null)
        {
            retryButton.onClick.RemoveListener(Restart);
            retryButton.onClick.AddListener(Restart);
        }
    }

    private void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystem = GameObject.Find("EventSystem");
        if (eventSystem == null)
        {
            eventSystem = new GameObject("EventSystem");
        }
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();
    }

    private Canvas EnsureCanvas()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas != null)
        {
            if (canvas.GetComponent<CanvasScaler>() == null)
            {
                canvas.gameObject.AddComponent<CanvasScaler>();
            }
            if (canvas.GetComponent<GraphicRaycaster>() == null)
            {
                canvas.gameObject.AddComponent<GraphicRaycaster>();
            }
            return canvas;
        }

        GameObject canvasObject = new GameObject("Canvas");
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<CanvasScaler>();
        canvasObject.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    private void EnsureStageUI(Canvas canvas)
    {
        if (canvas == null || stageText != null || retryButton != null)
        {
            return;
        }

        GameObject topBar = new GameObject("TopBar");
        topBar.transform.SetParent(canvas.transform, false);
        RectTransform topRect = topBar.AddComponent<RectTransform>();
        topRect.anchorMin = new Vector2(0f, 1f);
        topRect.anchorMax = new Vector2(1f, 1f);
        topRect.pivot = new Vector2(0.5f, 1f);
        topRect.sizeDelta = new Vector2(0f, 160f);
        topRect.anchoredPosition = Vector2.zero;

        Image topImage = topBar.AddComponent<Image>();
        topImage.color = new Color(0.1f, 0.1f, 0.1f, 0.6f);

        GameObject stageObject = new GameObject("StageText");
        stageObject.transform.SetParent(topBar.transform, false);
        stageText = stageObject.AddComponent<Text>();
        stageText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        stageText.fontSize = 48;
        stageText.alignment = TextAnchor.MiddleLeft;
        stageText.color = Color.white;
        RectTransform stageRect = stageObject.GetComponent<RectTransform>();
        stageRect.anchorMin = new Vector2(0f, 0f);
        stageRect.anchorMax = new Vector2(0.6f, 1f);
        stageRect.offsetMin = new Vector2(40f, 20f);
        stageRect.offsetMax = new Vector2(-20f, -20f);

        GameObject retryObject = new GameObject("RetryButton");
        retryObject.transform.SetParent(topBar.transform, false);
        Image retryImage = retryObject.AddComponent<Image>();
        retryImage.color = new Color(0.95f, 0.45f, 0.25f, 1f);
        retryButton = retryObject.AddComponent<Button>();
        RectTransform retryRect = retryObject.GetComponent<RectTransform>();
        retryRect.anchorMin = new Vector2(0.7f, 0.15f);
        retryRect.anchorMax = new Vector2(0.95f, 0.85f);
        retryRect.offsetMin = Vector2.zero;
        retryRect.offsetMax = Vector2.zero;

        GameObject retryTextObject = new GameObject("RetryText");
        retryTextObject.transform.SetParent(retryObject.transform, false);
        Text retryText = retryTextObject.AddComponent<Text>();
        retryText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        retryText.fontSize = 36;
        retryText.alignment = TextAnchor.MiddleCenter;
        retryText.color = Color.white;
        retryText.text = "Retry";
        RectTransform retryTextRect = retryTextObject.GetComponent<RectTransform>();
        retryTextRect.anchorMin = Vector2.zero;
        retryTextRect.anchorMax = Vector2.one;
        retryTextRect.offsetMin = Vector2.zero;
        retryTextRect.offsetMax = Vector2.zero;
    }

    private void Start()
    {
        BuildMaterials();
        InitializeLevel();
    }

    private void BuildMaterials()
    {
        coinMaterials.Clear();
        Color[] palette =
        {
            new Color(0.95f, 0.42f, 0.25f),
            new Color(0.25f, 0.65f, 0.95f),
            new Color(0.35f, 0.85f, 0.45f),
            new Color(0.95f, 0.85f, 0.3f),
            new Color(0.7f, 0.45f, 0.9f),
            new Color(0.3f, 0.9f, 0.9f)
        };

        for (int i = 0; i < colors; i++)
        {
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = palette[i % palette.Length];
            coinMaterials.Add(material);
        }
    }

    private void InitializeLevel()
    {
        ClearLevel();
        CreateSlots();
        List<int> colorIds = BuildColorIds();
        Shuffle(colorIds);

        int slotIndex = 0;
        foreach (int colorId in colorIds)
        {
            if (slotIndex >= activeSlots.Count - emptySlots)
            {
                break;
            }

            CoinSlot slot = activeSlots[slotIndex];
            Coin coin = CreateCoin(colorId, slot);
            slot.AddCoin(coin);

            if (slot.Count >= maxCoinsPerSlot)
            {
                slotIndex++;
            }
        }

        if (stackController != null)
        {
            stackController.SetSlots(activeSlots);
        }

        if (stageText != null)
        {
            stageText.text = "Stage 1";
        }
    }

    private void CreateSlots()
    {
        if (slotPrefab == null)
        {
            return;
        }

        if (slotAnchorRoot == null)
        {
            for (int i = 0; i < colors + emptySlots; i++)
            {
                GameObject anchor = new GameObject($"SlotAnchor_{i}");
                anchor.transform.SetParent(transform, false);
                anchor.transform.localPosition = new Vector3(-3f + i * 1.5f, 0f, 0f);
                SpawnSlot(anchor.transform);
            }
        }
        else
        {
            for (int i = 0; i < slotAnchorRoot.childCount; i++)
            {
                SpawnSlot(slotAnchorRoot.GetChild(i));
            }
        }
    }

    private void SpawnSlot(Transform anchor)
    {
        CoinSlot slot = Instantiate(slotPrefab, anchor.position, Quaternion.identity, transform);
        slot.name = $"Slot_{activeSlots.Count}";
        activeSlots.Add(slot);
    }

    private List<int> BuildColorIds()
    {
        List<int> colorIds = new List<int>();
        for (int colorId = 0; colorId < colors; colorId++)
        {
            for (int i = 0; i < maxCoinsPerSlot; i++)
            {
                colorIds.Add(colorId);
            }
        }

        return colorIds;
    }

    private Coin CreateCoin(int colorId, CoinSlot slot)
    {
        GameObject coinObject = new GameObject($"Coin_{colorId}");
        Coin coin = coinObject.AddComponent<Coin>();
        coin.EnsureRenderer();
        Material material = coinMaterials[colorId % coinMaterials.Count];
        coin.Initialize(colorId, material, slot);
        return coin;
    }

    private void Shuffle(List<int> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int j = Random.Range(i, list.Count);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    public void CheckForClear()
    {
        foreach (CoinSlot slot in activeSlots)
        {
            if (slot.IsEmpty)
            {
                continue;
            }

            if (!slot.IsUniform())
            {
                return;
            }
        }

        if (stageText != null)
        {
            stageText.text = "Clear!";
        }
    }

    public void Restart()
    {
        InitializeLevel();
    }

    private void ClearLevel()
    {
        foreach (CoinSlot slot in activeSlots)
        {
            if (slot == null)
            {
                continue;
            }
            Destroy(slot.gameObject);
        }
        activeSlots.Clear();
    }
}
