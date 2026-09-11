using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class HistorySlotUI
{
    public Image background;
    public TextMeshProUGUI numberText;
}

public class HistoryController : MonoBehaviour
{
    public HistorySlotUI[] slots;
    public Color emptyColor = new Color(1, 1, 1, 0.06f);
    public Color redColor = new Color(0.69f, 0.17f, 0.15f);
    public Color blackColor = new Color(0.10f, 0.10f, 0.10f);
    public Color greenColor = new Color(0.05f, 0.48f, 0.27f);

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
    }

    void OnDisable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged -= Refresh;
    }

    void Refresh()
    {
        var gm = GameManager.Instance;
        if (gm == null || slots == null) return;

        var recent = gm.RecentResults;
        for (int i = 0; i < slots.Length; i++)
        {
            var slot = slots[i];
            if (slot == null || slot.background == null) continue;

            if (i < recent.Count)
            {
                int number = recent[i];
                slot.background.color = RouletteData.GetColor(number) switch
                {
                    RouletteData.PocketColor.Red => redColor,
                    RouletteData.PocketColor.Black => blackColor,
                    _ => greenColor
                };
                if (slot.numberText != null) slot.numberText.text = number.ToString();
            }
            else
            {
                slot.background.color = emptyColor;
                if (slot.numberText != null) slot.numberText.text = "";
            }
        }
    }
}
