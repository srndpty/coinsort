using System.Collections.Generic;
using UnityEngine;

public class CoinSlot : MonoBehaviour
{
    [SerializeField] private int maxCoins = 4;
    [SerializeField] private float stackOffset = 0.22f;
    [SerializeField] private Renderer trayRenderer;
    [SerializeField] private Color trayColor = new Color(0.2f, 0.2f, 0.2f, 1f);
    [SerializeField] private Color highlightColor = new Color(0.9f, 0.8f, 0.2f, 1f);

    private readonly List<Coin> coins = new List<Coin>();
    private Material trayMaterialInstance;

    public int MaxCoins => maxCoins;
    public int Count => coins.Count;

    private void Awake()
    {
        EnsureTray();
    }

    private void EnsureTray()
    {
        if (trayRenderer == null)
        {
            GameObject tray = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tray.name = "Tray";
            tray.transform.SetParent(transform, false);
            tray.transform.localScale = new Vector3(1.1f, 0.08f, 1.1f);
            tray.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            trayRenderer = tray.GetComponent<Renderer>();

            Collider childCollider = tray.GetComponent<Collider>();
            if (childCollider != null)
            {
                Destroy(childCollider);
            }
        }

        trayMaterialInstance = trayRenderer.material;
        trayMaterialInstance.color = trayColor;

        if (GetComponent<Collider>() == null)
        {
            BoxCollider collider = gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.2f, 0f);
            collider.size = new Vector3(1.2f, 0.6f, 1.2f);
        }
    }

    public void SetHighlight(bool enabled)
    {
        if (trayMaterialInstance == null)
        {
            return;
        }

        trayMaterialInstance.color = enabled ? highlightColor : trayColor;
    }

    public bool IsEmpty => coins.Count == 0;
    public bool IsFull => coins.Count >= maxCoins;

    public bool IsUniform()
    {
        if (coins.Count <= 1)
        {
            return true;
        }

        int colorId = coins[0].ColorId;
        for (int i = 1; i < coins.Count; i++)
        {
            if (coins[i].ColorId != colorId)
            {
                return false;
            }
        }

        return true;
    }

    public int TopColorId()
    {
        if (coins.Count == 0)
        {
            return -1;
        }

        return coins[^1].ColorId;
    }

    public List<Coin> GetTopGroup()
    {
        List<Coin> group = new List<Coin>();
        if (coins.Count == 0)
        {
            return group;
        }

        int colorId = TopColorId();
        for (int i = coins.Count - 1; i >= 0; i--)
        {
            Coin coin = coins[i];
            if (coin.ColorId != colorId)
            {
                break;
            }

            group.Insert(0, coin);
        }

        return group;
    }

    public bool CanAcceptGroup(List<Coin> group)
    {
        if (group == null || group.Count == 0)
        {
            return false;
        }

        if (coins.Count + group.Count > maxCoins)
        {
            return false;
        }

        if (coins.Count == 0)
        {
            return true;
        }

        return TopColorId() == group[^1].ColorId;
    }

    public List<Coin> RemoveTopGroup()
    {
        List<Coin> group = GetTopGroup();
        if (group.Count == 0)
        {
            return group;
        }

        coins.RemoveRange(coins.Count - group.Count, group.Count);
        return group;
    }

    public void AddCoins(List<Coin> group)
    {
        foreach (Coin coin in group)
        {
            AddCoin(coin);
        }
    }

    public void AddCoin(Coin coin)
    {
        if (coin == null)
        {
            return;
        }

        coins.Add(coin);
        coin.SetCurrentSlot(this);
        coin.transform.SetParent(transform, false);
        coin.transform.localPosition = GetLocalPositionForIndex(coins.Count - 1);
    }

    public Vector3 GetWorldPositionForIndex(int index)
    {
        return transform.TransformPoint(GetLocalPositionForIndex(index));
    }

    public Vector3 GetLocalPositionForIndex(int index)
    {
        return new Vector3(0f, stackOffset * index, 0f);
    }

    public void Clear()
    {
        coins.Clear();
    }
}
