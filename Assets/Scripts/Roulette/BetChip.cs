using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(CanvasGroup))]
public class BetChip : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public int chipIndex;
    public RectTransform homeSlot;
    public RectTransform dragLayer;
    public TextMeshProUGUI valueText;

    RectTransform rt;
    CanvasGroup canvasGroup;

    public bool IsPlaced { get; private set; }
    public BetSelection PlacedSelection { get; private set; }

    void Awake()
    {
        rt = (RectTransform)transform;
        canvasGroup = GetComponent<CanvasGroup>();
    }

    void OnEnable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged += RefreshValue;
        RefreshValue();
    }

    void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged -= RefreshValue;
            GameManager.Instance.OnStateChanged += RefreshValue;
        }
        RefreshValue();
        SnapHome();
    }

    void OnDisable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged -= RefreshValue;
    }

    void RefreshValue()
    {
        if (valueText != null && GameManager.Instance != null)
            valueText.text = $"${GameManager.Instance.GetChipTokenValue(chipIndex):N0}";
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        // Stop blocking raycasts while dragging, so pointerCurrentRaycast reports
        // whatever cell is under the chip instead of the chip itself.
        canvasGroup.blocksRaycasts = false;
        rt.SetParent(dragLayer, true);
        rt.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(dragLayer, eventData.position, eventData.pressEventCamera, out var localPoint))
            rt.anchoredPosition = localPoint;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        BetCell cell = eventData.pointerCurrentRaycast.gameObject != null
            ? eventData.pointerCurrentRaycast.gameObject.GetComponentInParent<BetCell>()
            : null;

        if (cell != null)
        {
            IsPlaced = true;
            PlacedSelection = cell.Selection;
            rt.SetParent(cell.transform, false);
            rt.anchoredPosition = Vector2.zero;
        }
        else
        {
            IsPlaced = false;
            SnapHome();
        }

        canvasGroup.blocksRaycasts = true;
    }

    void SnapHome()
    {
        rt.SetParent(homeSlot, false);
        rt.anchoredPosition = Vector2.zero;
    }
}
