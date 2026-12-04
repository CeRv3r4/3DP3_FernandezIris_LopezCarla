using TMPro;
using UnityEngine;

public class GameUI : MonoBehaviour
{
    public TMP_Text m_CoinsText;

    private void Start()
    {
        DependencyInjector.GetDependency<CoinManager>().m_OnCoinAddedFn += OnCoinAdded;
    }

    private void OnDestroy()
    {
        DependencyInjector.GetDependency<CoinManager>().m_OnCoinAddedFn -= OnCoinAdded;
    }
    private void OnCoinAdded(int Coins)
    {
        m_CoinsText.text = Coins.ToString();
    }
}
