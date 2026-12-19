using UnityEngine;

public class CoinItem : MonoBehaviour, IRestartGameElement
{
    private void Start()
    {
        GameController.GetGameController().AddRestartGameElement(this);
    }

    public void Pick()
    {
        DependencyInjector.GetDependency<CoinManager>().AddCoin();
        gameObject.SetActive(false);
    }

    public void RestartGame()
    {
        gameObject.SetActive(true);
    }
}
