using UnityEngine;

// Reveals purchased extra chips as GameManager.ChipCountLevel increases.
// additionalChips[i] turns on once ChipCountLevel > i.
public class ChipUnlockController : MonoBehaviour
{
    public GameObject[] additionalChips;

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
        if (gm == null || additionalChips == null) return;

        for (int i = 0; i < additionalChips.Length; i++)
        {
            if (additionalChips[i] == null) continue;
            bool shouldBeActive = gm.ChipCountLevel > i;
            if (additionalChips[i].activeSelf != shouldBeActive)
                additionalChips[i].SetActive(shouldBeActive);
        }
    }
}
