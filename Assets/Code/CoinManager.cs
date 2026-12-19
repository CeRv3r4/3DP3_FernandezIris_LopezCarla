using UnityEngine;

public class CoinManager : MonoBehaviour, IRestartGameElement
{
    public delegate void OnCoinAddedFn(int Coins);
    public event OnCoinAddedFn m_OnCoinAddedFn;

    int m_Coins = 0;

    private void Awake()
    {
        DependencyInjector.AddDependency<CoinManager>(this);
    }

    private void Start()
    {
        GameController.GetGameController().AddRestartGameElement(this);
    }

    public void AddCoin()
    {
        ++m_Coins;
        m_OnCoinAddedFn?.Invoke(m_Coins);
    }

    public int GetCoins()
    {
        return m_Coins;
    }

    public void RestartGame()
    {
        m_Coins = 0;
        m_OnCoinAddedFn?.Invoke(m_Coins);
    }

}
