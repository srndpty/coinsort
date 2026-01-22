using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CoinStackController : MonoBehaviour
{
    [SerializeField] private Camera mainCamera;
    [SerializeField] private float dragPlaneHeight = 1.2f;
    [SerializeField] private float dragLift = 0.6f;
    [SerializeField] private float moveDuration = 0.15f;
    [SerializeField] private float returnDuration = 0.2f;

    private readonly List<CoinSlot> slots = new List<CoinSlot>();
    private CoinSlot activeSlot;
    private CoinSlot hoverSlot;
    private List<Coin> draggingGroup;
    private Vector3 dragOffset;
    private bool isDragging;

    private void Awake()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }
    }

    public void SetSlots(IEnumerable<CoinSlot> newSlots)
    {
        slots.Clear();
        slots.AddRange(newSlots);
    }

    private void Update()
    {
        if (mainCamera == null)
        {
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            TryStartDrag();
        }

        if (isDragging)
        {
            UpdateDrag();
        }

        if (Input.GetMouseButtonUp(0) && isDragging)
        {
            EndDrag();
        }
    }

    private void TryStartDrag()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit))
        {
            return;
        }

        Coin coin = hit.collider.GetComponentInParent<Coin>();
        if (coin == null || coin.CurrentSlot == null)
        {
            return;
        }

        activeSlot = coin.CurrentSlot;
        List<Coin> group = activeSlot.GetTopGroup();
        if (group.Count == 0 || !group.Contains(coin))
        {
            return;
        }

        draggingGroup = group;
        activeSlot.RemoveTopGroup();
        isDragging = true;

        Plane dragPlane = new Plane(Vector3.up, new Vector3(0f, dragPlaneHeight, 0f));
        if (dragPlane.Raycast(ray, out float enter))
        {
            Vector3 hitPoint = ray.GetPoint(enter);
            dragOffset = draggingGroup[^1].transform.position - hitPoint;
        }
    }

    private void UpdateDrag()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        Plane dragPlane = new Plane(Vector3.up, new Vector3(0f, dragPlaneHeight, 0f));
        if (!dragPlane.Raycast(ray, out float enter))
        {
            return;
        }

        Vector3 targetBase = ray.GetPoint(enter) + dragOffset + Vector3.up * dragLift;
        for (int i = 0; i < draggingGroup.Count; i++)
        {
            Coin coin = draggingGroup[i];
            coin.transform.position = targetBase + Vector3.up * (i * 0.22f);
        }

        UpdateHoverSlot();
    }

    private void UpdateHoverSlot()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        CoinSlot newHover = null;
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            newHover = hit.collider.GetComponentInParent<CoinSlot>();
        }

        if (newHover == hoverSlot)
        {
            return;
        }

        if (hoverSlot != null)
        {
            hoverSlot.SetHighlight(false);
        }

        hoverSlot = newHover;
        if (hoverSlot != null)
        {
            hoverSlot.SetHighlight(true);
        }
    }

    private void EndDrag()
    {
        if (hoverSlot != null)
        {
            hoverSlot.SetHighlight(false);
        }

        CoinSlot targetSlot = hoverSlot;
        hoverSlot = null;
        isDragging = false;

        if (targetSlot != null && targetSlot.CanAcceptGroup(draggingGroup))
        {
            StartCoroutine(AnimateMove(draggingGroup, targetSlot, moveDuration));
        }
        else
        {
            StartCoroutine(AnimateMove(draggingGroup, activeSlot, returnDuration));
        }

        draggingGroup = null;
        activeSlot = null;
    }

    private IEnumerator AnimateMove(List<Coin> group, CoinSlot targetSlot, float duration)
    {
        if (group == null || targetSlot == null)
        {
            yield break;
        }

        Vector3[] startPositions = new Vector3[group.Count];
        Vector3[] endPositions = new Vector3[group.Count];

        int startIndex = targetSlot.Count;
        for (int i = 0; i < group.Count; i++)
        {
            startPositions[i] = group[i].transform.position;
            endPositions[i] = targetSlot.GetWorldPositionForIndex(startIndex + i);
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            for (int i = 0; i < group.Count; i++)
            {
                group[i].transform.position = Vector3.Lerp(startPositions[i], endPositions[i], t);
            }
            yield return null;
        }

        targetSlot.AddCoins(group);

        GameManager manager = FindObjectOfType<GameManager>();
        if (manager != null)
        {
            manager.CheckForClear();
        }
    }
}
