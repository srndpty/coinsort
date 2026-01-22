using UnityEngine;

public class Coin : MonoBehaviour
{
    [SerializeField] private int colorId;
    [SerializeField] private Renderer cachedRenderer;

    public int ColorId => colorId;
    public CoinSlot CurrentSlot { get; private set; }

    public void Initialize(int newColorId, Material material, CoinSlot slot)
    {
        colorId = newColorId;
        CurrentSlot = slot;
        EnsureRenderer();
        if (cachedRenderer != null && material != null)
        {
            cachedRenderer.material = material;
        }
    }

    public void SetCurrentSlot(CoinSlot slot)
    {
        CurrentSlot = slot;
    }

    public void EnsureRenderer()
    {
        if (cachedRenderer != null)
        {
            return;
        }

        cachedRenderer = GetComponentInChildren<Renderer>();
        if (cachedRenderer != null)
        {
            return;
        }

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        visual.name = "Visual";
        visual.transform.SetParent(transform, false);
        visual.transform.localScale = new Vector3(0.8f, 0.15f, 0.8f);
        visual.transform.localPosition = Vector3.zero;
        cachedRenderer = visual.GetComponent<Renderer>();

        Collider childCollider = visual.GetComponent<Collider>();
        if (childCollider != null)
        {
            Destroy(childCollider);
        }

        if (GetComponent<Collider>() == null)
        {
            CapsuleCollider collider = gameObject.AddComponent<CapsuleCollider>();
            collider.direction = 1;
            collider.height = 0.3f;
            collider.radius = 0.4f;
        }
    }
}
