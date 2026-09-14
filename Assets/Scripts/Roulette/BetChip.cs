using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class BetChip : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public int chipIndex;
    public RectTransform homeSlot;
    public RectTransform dragLayer;
    public TextMeshProUGUI valueText;
    public BettingBoard board;

    // The rim and center disc, recolored to this chip's own token-value tier - independent of
    // whatever value (its own, or a stack total) ends up displayed in valueText.
    public Image baseRing;
    public Image innerDisc;

    protected RectTransform rt;
    protected CanvasGroup canvasGroup;

    public bool IsPlaced { get; protected set; }
    public BetSelection PlacedSelection { get; protected set; }

    protected virtual void Awake()
    {
        rt = (RectTransform)transform;
        canvasGroup = GetComponent<CanvasGroup>();
    }

    void OnEnable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged += Refresh;
        Refresh();
    }

    void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged -= Refresh;
            GameManager.Instance.OnStateChanged += Refresh;
        }
        Refresh();
        SnapHome();
    }

    protected virtual void OnDisable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged -= Refresh;
    }

    void Refresh()
    {
        RefreshColor();
        if (board != null)
            board.RefreshChipDisplays();
        else if (valueText != null)
            valueText.text = $"${GetStakeValue():N0}";
    }

    protected virtual void RefreshColor()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.chipTierColors == null || gm.chipTierColors.Length == 0) return;

        int level = Mathf.Clamp(gm.GetChipTokenLevel(chipIndex), 0, gm.chipTierColors.Length - 1);
        Color tierColor = gm.chipTierColors[level];
        if (baseRing != null) baseRing.color = tierColor;
        if (innerDisc != null) innerDisc.color = tierColor;
    }

    // The dollar amount this chip stakes when placed. Base chips draw this from their fixed,
    // free token-value tier; the High Risk Table overrides it with a player-set amount.
    public virtual double GetStakeValue() => GameManager.Instance != null ? GameManager.Instance.GetChipTokenValue(chipIndex) : 0;

    // Called by SpinController once per placed chip after a spin resolves. Base chips never had
    // a stake deducted (tokens are free), so whatever this returns is pure profit added on top
    // and the chip stays placed for the next spin. Overridden by HighRiskChip, which actually
    // risked money up front.
    public virtual double ResolveBet(int result, double multiplier)
    {
        if (!IsPlaced) return 0;
        return RouletteEngine.ComputeWinnings(PlacedSelection, result, GetStakeValue(), multiplier);
    }

    // Called by BettingBoard once it's worked out whether this chip is alone on its cell
    // (own value) or under/on top of others there (stack total on the topmost chip only).
    public virtual void SetDisplayValue(double value)
    {
        if (valueText != null) valueText.text = $"${value:N0}";
    }

    public virtual void SetDisplayText(string text)
    {
        if (valueText != null) valueText.text = text;
    }

    public virtual void ReturnToTray()
    {
        if (!IsPlaced) return;
        IsPlaced = false;
        SnapHome();
    }

    public virtual void OnBeginDrag(PointerEventData eventData)
    {
        // Stop blocking raycasts while dragging, so pointerCurrentRaycast reports
        // whatever cell is under the chip instead of the chip itself.
        canvasGroup.blocksRaycasts = false;
        rt.SetParent(dragLayer, true);
        rt.SetAsLastSibling();
        AudioManager.Instance?.PlayChipPickup();
    }

    public virtual void OnDrag(PointerEventData eventData)
    {
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(dragLayer, eventData.position, eventData.pressEventCamera, out var localPoint))
            rt.anchoredPosition = localPoint;
    }

    public virtual void OnEndDrag(PointerEventData eventData)
    {
        BetCell cell = FindCellUnderPointer(eventData);

        if (cell != null)
        {
            IsPlaced = true;
            PlacedSelection = cell.Selection;
            PlaceOnCell(cell);
        }
        else
        {
            IsPlaced = false;
            SnapHome();
        }

        FinishDrag();
        if (board != null) board.RefreshChipDisplays();
    }

    protected BetCell FindCellUnderPointer(PointerEventData eventData) =>
        eventData.pointerCurrentRaycast.gameObject != null
            ? eventData.pointerCurrentRaycast.gameObject.GetComponentInParent<BetCell>()
            : null;

    protected void PlaceOnCell(BetCell cell)
    {
        rt.SetParent(cell.transform, false);
        rt.anchoredPosition = Vector2.zero;
        AudioManager.Instance?.PlayChipPlace();
    }

    protected void FinishDrag()
    {
        canvasGroup.blocksRaycasts = true;
    }

    protected virtual void SnapHome()
    {
        rt.SetParent(homeSlot, false);
        rt.anchoredPosition = Vector2.zero;
    }
}
