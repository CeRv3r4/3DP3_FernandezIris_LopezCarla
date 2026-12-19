using UnityEngine;

public class LifeManager : MonoBehaviour, IRestartGameElement
{
    public int m_MaxHealth = 8;
    public int m_InitialLives = 3;
    public delegate void OnHealthChangedFn(int Health, int MaxHealth);
    public event OnHealthChangedFn m_OnHealthChangedFn;
    public delegate void OnLivesChangedFn(int Lives);
    public event OnLivesChangedFn m_OnLivesChangedFn;

    int m_Health;
    int m_Lives;

    private void Awake()
    {
        DependencyInjector.AddDependency<LifeManager>(this);
        m_Health = m_MaxHealth;
        m_Lives = m_InitialLives;
    }

    private void Start()
    {
        GameController.GetGameController().AddRestartGameElement(this);
    }

    public int GetHealth() { return m_Health; }
    public int GetLives() { return m_Lives; }
    public int GetMaxHealth() { return m_MaxHealth; }

    public bool Damage(int Portions)
    {
        m_Health = Mathf.Max(0, m_Health - Portions);
        m_OnHealthChangedFn?.Invoke(m_Health, m_MaxHealth);
        return m_Health <= 0;
    }

    public void Heal(int Portions)
    {
        m_Health = Mathf.Min(m_MaxHealth, m_Health + Portions);
        m_OnHealthChangedFn?.Invoke(m_Health, m_MaxHealth);
    }

    public bool LoseLife()
    {
        m_Lives = Mathf.Max(0, m_Lives - 1);
        m_OnLivesChangedFn?.Invoke(m_Lives);
        return m_Lives > 0;
    }

    public void ResetLives()
    {
        m_Lives = m_InitialLives;
        m_OnLivesChangedFn?.Invoke(m_Lives);
    }

    public void RestartGame()
    {
        m_Health = m_MaxHealth;
        m_OnHealthChangedFn?.Invoke(m_Health, m_MaxHealth);
    }
}
