using UnityEngine;

public class HeartItem : MonoBehaviour, IRestartGameElement
{
    public int m_HealPortions = 2;

    private void Start()
    {
        GameController.GetGameController().AddRestartGameElement(this);
    }

    public void Pick()
    {
        DependencyInjector.GetDependency<LifeManager>().Heal(m_HealPortions);
        gameObject.SetActive(false);
    }

    public void RestartGame()
    {
        gameObject.SetActive(true);
    }
}
