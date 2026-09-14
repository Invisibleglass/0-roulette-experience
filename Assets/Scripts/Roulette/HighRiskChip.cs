using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// The High Risk Table's single chip. Unlike BetChip's free tokens, this one actually stakes
// real currency: the amount typed into amountInput is deducted from the balance the moment
// it's dropped on a cell, refunded if pulled back before spinning, and paid out (stake plus
// winnings) or lost outright when the spin resolves.
public class HighRiskChip : BetChip
{
    public TMP_InputField amountInput;

    double stakedAmount;

    public override double GetStakeValue() => IsPlaced ? stakedAmount : ReadInputAmount();

    double ReadInputAmount()
    {
        var gm = GameManager.Instance;
        double maxAmount = gm != null ? System.Math.Max(1, gm.Currency) : 1;
        double v = 1;
        if (amountInput != null) double.TryParse(amountInput.text, out v);
        return Mathf.Clamp((float)v, 1f, (float)maxAmount);
    }

    protected override void RefreshColor()
    {
        // A fixed high-risk look (dark red rim, black center) rather than a token-tier color -
        // this chip's value is whatever the player typed in, not a purchasable tier.
        if (baseRing != null) baseRing.color = new Color(0.55f, 0.08f, 0.08f);
        if (innerDisc != null) innerDisc.color = new Color(0.08f, 0.08f, 0.08f);
    }

    public override void OnBeginDrag(PointerEventData eventData)
    {
        // Picking a placed chip back up cancels that bet - refund now, and OnEndDrag will
        // charge again for wherever (if anywhere) it ends up landing.
        if (IsPlaced)
        {
            RefundStake();
            IsPlaced = false;
        }
        base.OnBeginDrag(eventData);
    }

    public override void OnEndDrag(PointerEventData eventData)
    {
        BetCell cell = FindCellUnderPointer(eventData);
        var gm = GameManager.Instance;
        double stake = ReadInputAmount();

        if (cell != null && gm != null && gm.TrySpendCurrency(stake))
        {
            IsPlaced = true;
            PlacedSelection = cell.Selection;
            stakedAmount = stake;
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

    public override void ReturnToTray()
    {
        if (!IsPlaced) return;
        RefundStake();
        IsPlaced = false;
        SnapHome();
    }

    // Pays out (stake + winnings) on a win, or nothing on a loss - the stake was already taken
    // off the balance at placement time, so a loss just leaves it spent. Either way the bet is
    // cleared: real-money bets don't silently carry over to the next spin like free tokens do.
    // The winnings themselves (not the stake return) get an extra highRiskPayoutMultiplier on
    // top of the standard table's own payout odds and win multiplier - the reward side of
    // actually risking real money here instead of a free token.
    public override double ResolveBet(int result, double multiplier)
    {
        if (!IsPlaced) return 0;

        double stake = stakedAmount;
        stakedAmount = 0;
        IsPlaced = false;
        SnapHome();

        var gm = GameManager.Instance;
        double payoutMultiplier = gm != null ? gm.highRiskPayoutMultiplier : 1.0;
        double winnings = RouletteEngine.ComputeWinnings(PlacedSelection, result, stake, multiplier) * payoutMultiplier;
        return winnings > 0 ? stake + winnings : 0;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        RefundStake();
    }

    void RefundStake()
    {
        if (stakedAmount > 0 && GameManager.Instance != null)
            GameManager.Instance.AddCurrency(stakedAmount);
        stakedAmount = 0;
    }
}
