using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    public TMP_Text m_CoinsText;
    [Header("Life HUD")]
    public RectTransform m_LifePanel;
    public Image m_HealthFill;
    public TMP_Text m_LivesText;
    public float m_HiddenOffset = 200.0f;
    public float m_SlideTime = 0.3f;
    public float m_VisibleTime = 2.0f;

    Vector2 m_ShownPosition;
    Vector2 m_HiddenPosition;
    Coroutine m_LifeRoutine;

    private void Start()
    {
        DependencyInjector.GetDependency<CoinManager>().m_OnCoinAddedFn += OnCoinAdded;

        LifeManager l_Life = DependencyInjector.GetDependency<LifeManager>();
        l_Life.m_OnHealthChangedFn += OnHealthChanged;
        l_Life.m_OnLivesChangedFn += OnLivesChanged;

        m_ShownPosition = m_LifePanel.anchoredPosition;
        m_HiddenPosition = m_ShownPosition + Vector2.up * m_HiddenOffset;
        m_LifePanel.anchoredPosition = m_HiddenPosition;

        m_HealthFill.fillAmount = (float)l_Life.GetHealth() / l_Life.GetMaxHealth();
        m_LivesText.text = l_Life.GetLives().ToString();
    }

    private void OnDestroy()
    {
        DependencyInjector.GetDependency<CoinManager>().m_OnCoinAddedFn -= OnCoinAdded;

        LifeManager l_Life = DependencyInjector.GetDependency<LifeManager>();
        if (l_Life != null)
        {
            l_Life.m_OnHealthChangedFn -= OnHealthChanged;
            l_Life.m_OnLivesChangedFn -= OnLivesChanged;
        }
    }
    private void OnCoinAdded(int Coins)
    {
        m_CoinsText.text = Coins.ToString();
    }

    private void OnLivesChanged(int Lives)
    {
        m_LivesText.text = Lives.ToString();
    }

    private void OnHealthChanged(int Health, int MaxHealth)
    {
        m_HealthFill.fillAmount = (float)Health / MaxHealth;
        if (m_LifeRoutine != null)
            StopCoroutine(m_LifeRoutine);
        m_LifeRoutine = StartCoroutine(ShowLifePanel());
    }

    IEnumerator ShowLifePanel()
    {
        yield return Slide(m_LifePanel.anchoredPosition, m_ShownPosition);
        yield return new WaitForSecondsRealtime(m_VisibleTime);
        yield return Slide(m_LifePanel.anchoredPosition, m_HiddenPosition);
        m_LifeRoutine = null;
    }

    IEnumerator Slide(Vector2 From, Vector2 To)
    {
        float l_Time = 0.0f;
        while (l_Time < m_SlideTime)
        {
            l_Time += Time.unscaledDeltaTime;
            m_LifePanel.anchoredPosition = Vector2.Lerp(From, To, Mathf.SmoothStep(0.0f, 1.0f, l_Time / m_SlideTime));
            yield return null;
        }
        m_LifePanel.anchoredPosition = To;
    }
}
