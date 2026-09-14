using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BettingBoard : MonoBehaviour
{
    public Button resetButton;

    // Populated by the editor scene builder at edit time, so these must be
    // [SerializeField] (and not readonly) to survive scene save / domain reload.
    [SerializeField] List<BetCell> cells = new List<BetCell>();
    [SerializeField] List<BetChip> chips = new List<BetChip>();
    readonly List<BetCell> lastHighlighted = new List<BetCell>();

    public IReadOnlyList<BetChip> Chips => chips;

    void Awake()
    {
        if (resetButton != null)
            resetButton.onClick.AddListener(ResetAllChips);
    }

    public void RegisterCell(BetCell cell)
    {
        cells.Add(cell);
    }

    public void RegisterChip(BetChip chip)
    {
        chips.Add(chip);
    }

    // Chips placed on the same cell stack visually (each drop parents onto the cell and lands
    // as the last sibling); this shows the combined total on whichever one ends up on top,
    // rather than each chip showing only its own value once others are stacked on it.
    public void RefreshChipDisplays()
    {
        var totals = new Dictionary<Transform, double>();
        var topChip = new Dictionary<Transform, BetChip>();

        foreach (var chip in chips)
        {
            if (chip == null || !chip.gameObject.activeInHierarchy) continue;
            double value = chip.GetStakeValue();

            if (!chip.IsPlaced)
            {
                chip.SetDisplayValue(value);
                continue;
            }

            Transform parent = chip.transform.parent;
            totals[parent] = totals.TryGetValue(parent, out double existing) ? existing + value : value;

            if (!topChip.TryGetValue(parent, out BetChip current) ||
                chip.transform.GetSiblingIndex() > current.transform.GetSiblingIndex())
                topChip[parent] = chip;
        }

        foreach (var kvp in topChip)
        {
            kvp.Value.SetDisplayValue(totals[kvp.Key]);
            foreach (var chip in chips)
            {
                if (chip != null && chip != kvp.Value && chip.IsPlaced && chip.transform.parent == kvp.Key)
                    chip.SetDisplayText("");
            }
        }
    }

    public void ResetAllChips()
    {
        foreach (var chip in chips)
        {
            if (chip != null) chip.ReturnToTray();
        }
        RefreshChipDisplays();
    }

    // Marks winning cells with a gold outline overlay rather than overwriting their fill color,
    // so a winning cell still reads as red/black/green while it's highlighted.
    public void HighlightWinners(int result)
    {
        ClearHighlights();
        foreach (var cell in cells)
        {
            if (cell.Selection.Wins(result) && cell.highlightOverlay != null)
            {
                cell.highlightOverlay.gameObject.SetActive(true);
                lastHighlighted.Add(cell);
            }
        }
    }

    public void ClearHighlights()
    {
        foreach (var cell in lastHighlighted)
        {
            if (cell != null && cell.highlightOverlay != null)
                cell.highlightOverlay.gameObject.SetActive(false);
        }
        lastHighlighted.Clear();
    }
}
