using UnityEngine;
using UnityEngine.UI;

public class BetCell : MonoBehaviour
{
    public BetType betType;
    public int number = -1; // only used for Straight
    public Image background;
    public Image highlightOverlay;

    public BetSelection Selection => new BetSelection(betType, number);
}
