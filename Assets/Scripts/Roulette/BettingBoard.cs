using System.Collections.Generic;
using UnityEngine;

public class BettingBoard : MonoBehaviour
{
    public Color winHighlight = new Color(0.88f, 0.72f, 0.3f);

    // Populated by the editor scene builder at edit time, so these must be
    // [SerializeField] (and not readonly) to survive scene save / domain reload.
    [SerializeField] List<BetCell> cells = new List<BetCell>();
    [SerializeField] List<BetChip> chips = new List<BetChip>();
    readonly List<(BetCell cell, Color original)> lastHighlighted = new List<(BetCell, Color)>();

    public IReadOnlyList<BetChip> Chips => chips;

    public void RegisterCell(BetCell cell)
    {
        cells.Add(cell);
    }

    public void RegisterChip(BetChip chip)
    {
        chips.Add(chip);
    }

    public void HighlightWinners(int result)
    {
        ClearHighlights();
        foreach (var cell in cells)
        {
            if (cell.Selection.Wins(result) && cell.background != null)
            {
                lastHighlighted.Add((cell, cell.background.color));
                cell.background.color = winHighlight;
            }
        }
    }

    public void ClearHighlights()
    {
        foreach (var (cell, original) in lastHighlighted)
        {
            if (cell != null && cell.background != null)
                cell.background.color = original;
        }
        lastHighlighted.Clear();
    }
}
