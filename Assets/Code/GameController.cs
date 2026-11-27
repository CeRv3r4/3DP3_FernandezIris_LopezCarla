using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public interface IRestartGameElement
{
    void RestartGame();
}

public class GameController : MonoBehaviour
{
    static GameController m_GameController;
    List<IRestartGameElement> m_RestartGameElements = new List<IRestartGameElement>();

    private void Awake()
    {
        if (m_GameController == null)
        {
            m_GameController = this;
            GameObject.DontDestroyOnLoad(gameObject);
        }
        else
        {
            GameObject.Destroy(this);
        }
    }

    public static GameController GetGameController()
    {
        return m_GameController;
    }

    public void RestartGame()
    {
        foreach(IRestartGameElement l_RestartGameElement in m_RestartGameElements)
        {
            l_RestartGameElement.RestartGame();
        }
    }

    public void AddRestartGameElement(IRestartGameElement RestartGameElement)
    {
        m_RestartGameElements.Add(RestartGameElement);
    }

}
