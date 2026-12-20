using UnityEngine;
using System.Collections;

public class GoombaEnemy : MonoBehaviour, IRestartGameElement
{
    enum State { Patrol, Alert }
    State m_State = State.Patrol;

    [Header("Patrol")]
    public float m_PatrolSpeed = 1.5f;
    public float m_PatrolRadius = 5.0f;
    public float m_WaitTime = 1.0f;
    public float m_MaxPatrolTime = 6.0f;

    [Header("Alert")]
    public float m_AlertDistance = 6.0f;
    public float m_LoseDistance = 9.0f;
    public float m_ChaseSpeed = 4.0f;
    public float m_AlertPauseTime = 0.6f;

    [Header("Attack")]
    public float m_TouchDistance = 1.3f;
    public float m_DamageInterval = 1.0f;
    public int m_Damage = 1;
    public float m_MaxHeightDifference = 1.0f;

    [Header("Death")]
    public float m_DeathTime = 1.0f;

    public float m_RotationLerpPct = 8.0f;

    CharacterController m_CharacterController;
    Animator m_Animator;
    MarioController m_Mario;
    Vector3 m_StartPosition;
    Quaternion m_StartRotation;
    Vector3 m_PatrolTarget;
    float m_WaitTimer = 0.0f;
    float m_PatrolTimer = 0.0f;
    float m_DamageTimer = 0.0f;
    float m_AlertTimer = 0.0f;
    float m_VerticalSpeed = 0.0f;
    bool m_IsDead = false;

    private void Awake()
    {
        m_CharacterController = GetComponent<CharacterController>();

        if (m_CharacterController == null)
        {
            m_CharacterController = GetComponentInChildren<CharacterController>(true);
        }

        if (m_CharacterController == null)
        {
            m_CharacterController = GetComponentInParent<CharacterController>();
        }

        m_Animator = GetComponent<Animator>();

        if (m_Animator == null)
        {
            m_Animator = GetComponentInChildren<Animator>(true);
        }

        if (m_Animator == null)
        {
            m_Animator = GetComponentInParent<Animator>();
        }

    }

    private void Start()
    {
        m_StartPosition = transform.position;
        m_StartRotation = transform.rotation;
        m_Mario = DependencyInjector.GetDependency<MarioController>();
        GameController.GetGameController().AddRestartGameElement(this);
        PickPatrolTarget();
    }

    private void Update()
    {
        if (m_Mario == null || m_IsDead || m_CharacterController == null)
        {
            return;
        }

        if (m_Mario == null)
        {
            m_Mario = DependencyInjector.GetDependency<MarioController>();
        }
        if (m_Mario == null || m_IsDead)
        {
            return;
        }

        Vector3 l_ToMario = m_Mario.transform.position - transform.position;
        l_ToMario.y = 0.0f;
        float l_Distance = l_ToMario.magnitude;
        bool l_MarioDead = m_Mario.IsDead();

        if (m_State == State.Patrol)
        {
            if (!l_MarioDead && l_Distance < m_AlertDistance)
                SetAlert();
        }
        else if (l_MarioDead || l_Distance > m_LoseDistance)
        {
            SetPatrol();
        }

        // Movimiento según el estado
        Vector3 l_Velocity = Vector3.zero;
        if (m_State == State.Patrol)
        {
            l_Velocity = UpdatePatrol();
        }
        else
        {
            if (m_AlertTimer > 0.0f)
            {
                m_AlertTimer -= Time.deltaTime;
                l_Velocity = Vector3.zero;
                if (l_ToMario.sqrMagnitude > 0.001f)
                {
                    Quaternion l_Look = Quaternion.LookRotation(l_ToMario.normalized);
                    transform.rotation = Quaternion.Lerp(transform.rotation, l_Look, m_RotationLerpPct * Time.deltaTime);
                }
            }
            else
            {
                l_Velocity = l_ToMario.normalized * m_ChaseSpeed;
            }
        }

        if (l_Velocity.sqrMagnitude > 0.001f)
        {
            Quaternion l_Desired = Quaternion.LookRotation(l_Velocity.normalized);
            transform.rotation = Quaternion.Lerp(transform.rotation, l_Desired, m_RotationLerpPct * Time.deltaTime);
        }

        m_VerticalSpeed += Physics.gravity.y * Time.deltaTime;
        Vector3 l_Move = l_Velocity * Time.deltaTime;
        l_Move.y = m_VerticalSpeed * Time.deltaTime;
        if (m_IsDead ||m_CharacterController == null ||!m_CharacterController.enabled ||!m_CharacterController.gameObject.activeInHierarchy)
        {
            return;
        }
        CollisionFlags l_Flags = m_CharacterController.Move(l_Move);
        if ((l_Flags & CollisionFlags.Below) != 0)
            m_VerticalSpeed = 0.0f;

        UpdateAttack(l_Distance, l_MarioDead);
    }

    void SetAlert()
    {
        m_State = State.Alert;
        m_AlertTimer = m_AlertPauseTime;

        if (m_Animator != null)
        {
            m_Animator.SetTrigger("Alert");
            m_Animator.SetBool("Chasing", true);
        }
    }

    void SetPatrol()
    {
        m_State = State.Patrol;

        if (m_Animator != null)
            m_Animator.SetBool("Chasing", false);

        PickPatrolTarget();
    }

    Vector3 UpdatePatrol()
    {
        if (m_WaitTimer > 0.0f)
        {
            m_WaitTimer -= Time.deltaTime;
            return Vector3.zero;
        }

        m_PatrolTimer += Time.deltaTime;
        Vector3 l_Direction = m_PatrolTarget - transform.position;
        l_Direction.y = 0.0f;

        if (l_Direction.magnitude < 0.3f || m_PatrolTimer > m_MaxPatrolTime)
        {
            m_WaitTimer = m_WaitTime;
            PickPatrolTarget();
            return Vector3.zero;
        }
        return l_Direction.normalized * m_PatrolSpeed;
    }

    void PickPatrolTarget()
    {
        Vector2 l_Random = Random.insideUnitCircle * m_PatrolRadius;
        m_PatrolTarget = m_StartPosition + new Vector3(l_Random.x, 0.0f, l_Random.y);
        m_PatrolTimer = 0.0f;
    }

    void UpdateAttack(float Distance, bool MarioDead)
    {
        bool l_Touching = !MarioDead
            && m_AlertTimer <= 0.0f
            && Distance < m_TouchDistance
            && m_Mario.transform.position.y < transform.position.y + m_MaxHeightDifference;

        if (l_Touching)
        {
            m_DamageTimer -= Time.deltaTime;
            if (m_DamageTimer <= 0.0f)
            {
                m_Mario.Hit(m_Damage);
                m_DamageTimer = m_DamageInterval;
            }
        }
        else
        {
            m_DamageTimer = 0.0f;
        }
    }

    public void Kill()
    {
        if (m_IsDead)
            return;
        m_IsDead = true;
        m_CharacterController.enabled = false; 
        m_Animator.SetTrigger("Die");
        StartCoroutine(DeathRoutine());
    }

    IEnumerator DeathRoutine()
    {
        yield return new WaitForSeconds(m_DeathTime);
        gameObject.SetActive(false);
    }

    public void RestartGame()
    {
        StopAllCoroutines();

        if (m_CharacterController == null)
        {
            m_CharacterController = GetComponent<CharacterController>();

            if (m_CharacterController == null)
                m_CharacterController = GetComponentInChildren<CharacterController>(true);

            if (m_CharacterController == null)
                m_CharacterController = GetComponentInParent<CharacterController>();
        }

        if (m_CharacterController != null)
            m_CharacterController.enabled = false;

        transform.position = m_StartPosition;
        transform.rotation = m_StartRotation;

        if (m_CharacterController != null)
            m_CharacterController.enabled = true;

        gameObject.SetActive(true);
        m_IsDead = false;
        m_State = State.Patrol;
        m_VerticalSpeed = 0.0f;
        m_DamageTimer = 0.0f;
        m_AlertTimer = 0.0f;

        if (m_Animator != null)
        {
            m_Animator.Rebind();
            m_Animator.Update(0.0f);
            m_Animator.SetTrigger("Die");
        }


        PickPatrolTarget();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, m_AlertDistance);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, m_TouchDistance);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(Application.isPlaying ? m_StartPosition : transform.position, m_PatrolRadius);
    }
}
