using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class MarioController : MonoBehaviour, IRestartGameElement
{
    Vector3 m_StartPosition;
    Quaternion m_StartRotation;
    CharacterController m_CharacterController;
    Animator m_Animator;
    public Camera m_Camera;
    public float m_WalkSpeed = 4.0f;
    public float m_RunSpeed = 8.0f;
    public float m_RotationLerpPct = 10.0f;
    public float m_JumpSpeed = 0.0f;
    float m_VerticalSpeed = 0.0f;

    [Header("Punch")]
    public float m_PunchComboTime = 1.0f;
    float m_LastPunchFinishedTime = 0.0f;
    bool m_IsPunching = false;
    int m_PunchId = 0;

    [Header("Jump combo")]
    public float m_DoubleJumpSpeed = 10.0f;
    public float m_TripleJumpSpeed = 13.0f;
    public float m_JumpComboTime = 0.4f;
    int m_JumpId = 0;  // 0 es ninguno, 1 es el normal, 2 el salto doble y 3 el salto triple
    float m_LastLandTime = -10.0f;
    bool m_OnGround = false;

    [Header("Death")]
    public float m_DieTime = 2.0f;
    bool m_IsDead = false;


    Checkpoint m_CurrentCheckpoint;

    [Header("Platforms")]
    public float m_PlatformMaxAngle = 30.0f;
    Collider m_AttachedPlatform;
    public float m_BridgePushForce = 30.0f;

    [Header("Enemies")]
    public float m_BounceSpeed = 6.0f;
    bool m_HasBounced = false;

    [Header("Input")]
    public Key m_RightKeyControl = Key.D;
    public Key m_LeftKeyControl = Key.A;
    public Key m_ForwardKeyControl = Key.W;
    public Key m_BackwardKeyControl = Key.S;
    public Key m_RunKeyControl = Key.LeftShift;
    public Key m_JumpKeyControl = Key.Space;
    public Key m_RestartDebugKeyController = Key.R;

    [Header("Collider")]
    public GameObject m_RightHandCollider;
    public GameObject m_LeftHandCollider;
    public GameObject m_KickHandCollider;

    private void Awake()
    {
        m_CharacterController = GetComponent<CharacterController>();
        m_Animator = GetComponent<Animator>();
        DependencyInjector.AddDependency<MarioController>(this);
    }

    void Start()
    {
        m_RightHandCollider.SetActive(false);
        m_LeftHandCollider.SetActive(false);
        m_KickHandCollider.SetActive(false);
        m_StartPosition = transform.position;
        m_StartRotation = transform.rotation;
        GameController.GetGameController().AddRestartGameElement(this);

    }

    void Update()
    {
        if (m_IsDead)
        {
            return;
        }

        Vector3 l_Right = m_Camera.transform.right;
        Vector3 l_Forward = m_Camera.transform.forward;
        l_Right.y = 0.0f;
        l_Forward.y = 0.0f;

        l_Right.Normalize();
        l_Forward.Normalize();

        Vector3 l_Direction = Vector3.zero;
        
        if (Keyboard.current[m_RightKeyControl].isPressed)
        {
            l_Direction = l_Right;

        }
        else if (Keyboard.current[m_LeftKeyControl].isPressed)
        {
            l_Direction = -l_Right;
        }


        if (Keyboard.current[m_ForwardKeyControl].isPressed)
        {
            l_Direction += l_Forward;
        }
        else if (Keyboard.current[m_BackwardKeyControl].isPressed)
        {
            l_Direction -= l_Forward;
        }


        bool l_IsMoving = l_Direction.sqrMagnitude > 0.5f;
        float l_AnimatorSpeed = 0.0f;
        float l_Speed = m_WalkSpeed;
        l_Direction.Normalize();
        

        if (l_IsMoving)
        {
            if (Keyboard.current[m_RunKeyControl].isPressed)
            {
                l_Speed = m_RunSpeed;
                l_AnimatorSpeed = 1.0f;

            }
            else
            {
                l_AnimatorSpeed = 0.3f;

            }

            Quaternion l_DesiredRotation = Quaternion.LookRotation(l_Direction);
            transform.rotation = Quaternion.Lerp(transform.rotation, l_DesiredRotation, m_RotationLerpPct * Time.deltaTime);
        }

        if (Keyboard.current[m_JumpKeyControl].wasPressedThisFrame && m_OnGround)
        {
            Jump();
        }

        UpdatePunch();

        if (Keyboard.current[m_RestartDebugKeyController].wasPressedThisFrame)
        {
            GameController.GetGameController().RestartGame();
        }

        m_Animator.SetFloat("Speed", l_AnimatorSpeed);
        
        l_Direction *= l_Speed * Time.deltaTime;

        m_VerticalSpeed += Physics.gravity.y * Time.deltaTime;
        l_Direction.y += m_VerticalSpeed * Time.deltaTime;
        CollisionFlags l_CollisionFlags = m_CharacterController.Move(l_Direction);

        bool l_WasOnGround = m_OnGround;
        m_OnGround = (l_CollisionFlags & CollisionFlags.Below) != 0;
        m_Animator.SetBool("Grounded", m_OnGround);
        if (!l_WasOnGround && m_OnGround)
        {
            m_LastLandTime = Time.time;
        }

        if (m_HasBounced)
        {
            m_HasBounced = false;
        }
        else if ((l_CollisionFlags & CollisionFlags.Below) != 0 || ((l_CollisionFlags & CollisionFlags.Above) != 0 && m_VerticalSpeed > 0.0f))
        {
            m_VerticalSpeed = 0.0f;
        }



        if (Keyboard.current[Key.K].wasPressedThisFrame)
        {
            Hit(1);

        }  // BORRAR DESPRES



    }

    void Jump()
    {
        bool l_InCombo = Time.time - m_LastLandTime <= m_JumpComboTime;
        m_JumpId = l_InCombo ? (m_JumpId % 3) + 1 : 1;

        switch (m_JumpId)
        {
            case 1: m_VerticalSpeed = m_JumpSpeed; break;
            case 2: m_VerticalSpeed = m_DoubleJumpSpeed; break;
            case 3: m_VerticalSpeed = m_TripleJumpSpeed; break;
        }

        m_OnGround = false;
        m_Animator.SetBool("Grounded", false);
        m_Animator.SetInteger("JumpId", m_JumpId);
        m_Animator.SetTrigger("Jump");
    }

    public void RestartGame()
    {
        m_IsDead = false;
        m_VerticalSpeed = 0.0f;
        m_Animator.Rebind();
        m_Animator.Update(0.0f);
        m_CharacterController.enabled = false;

        if(m_CurrentCheckpoint != null)
        {
            transform.position = m_CurrentCheckpoint.m_RespawnPosition.position;
            transform.rotation = m_CurrentCheckpoint.m_RespawnPosition.rotation;
        }
        else
        {
            transform.position = m_StartPosition;
            transform.rotation = m_StartRotation;
        }

        m_CharacterController.enabled = true;
    }
    void UpdatePunch()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame && CanPunch())
        {
            Punch();

        }
    }

    bool CanPunch()
    {
        return !m_IsPunching;
    }

    public void FinishPunch()
    {
        SetIsPunching(false);
    }

    public void SetIsPunching(bool IsPunching)
    {
        m_IsPunching = IsPunching;
        if (!IsPunching)
        {
            m_LastPunchFinishedTime = Time.time;
        }
    }

    void Punch()
    {
        SetIsPunching(true);
        float l_TotalTimeSinceLastPunch = Time.time - m_LastPunchFinishedTime;
        if(l_TotalTimeSinceLastPunch <= m_PunchComboTime)
        {
            m_PunchId = (m_PunchId + 1) % 3;
        }
        else
        {
            m_PunchId = 0;

        }
        m_Animator.SetTrigger("Punch");
        m_Animator.SetInteger("PunchId", m_PunchId);

    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Elevator"))
        {
            if (CanAttachToPlatform(other))
            {
                AttachPlatform(other);
            }
        }else if (other.CompareTag("Checkpoint"))
        {
            m_CurrentCheckpoint = other.GetComponent<Checkpoint>();
        }
        else if (other.CompareTag("Coin"))
        {
            other.GetComponent<CoinItem>().Pick();
        }
        else if (other.CompareTag("Heart"))
        {
            other.GetComponent<HeartItem>().Pick();
        }
    }
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Elevator") && other == m_AttachedPlatform)
        {
            DetachPlatform();
        }
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.normal.y > 0.5f)
        {
            HingeJoint l_Hinge = hit.collider.GetComponentInParent<HingeJoint>();

            if (l_Hinge != null)
            {
                Rigidbody l_BridgeBody = l_Hinge.GetComponent<Rigidbody>();

                if (l_BridgeBody != null && !l_BridgeBody.isKinematic)
                {
                    l_BridgeBody.AddForceAtPosition(
                        Vector3.down * m_BridgePushForce,
                        hit.point,
                        ForceMode.Force
                    );
                }
            }
        }
        GoombaEnemy l_Goomba = hit.collider.GetComponentInParent<GoombaEnemy>();

        if (l_Goomba != null && CanKillWithFeet(hit))
        {
            l_Goomba.Kill();
            JumpOverEnemy();
        }
    }

        bool CanKillWithFeet(ControllerColliderHit hit)
    {
        return m_VerticalSpeed < 0.0f && (hit.normal.y > 0.3f || hit.moveDirection.y < -0.3f);
    }

    void JumpOverEnemy()
    {
        m_VerticalSpeed = m_BounceSpeed;
        m_HasBounced = true;
    }

    public void Hit(int Portions)
    {
        if (m_IsDead)
            return;
        bool l_Dead = DependencyInjector.GetDependency<LifeManager>().Damage(Portions);
        if (l_Dead)
            Die();
        // si no muere, aquí iría el estado Hit (animación + empujón)
    }

    public void Die()
    {
        if (m_IsDead)
            return;
        m_IsDead = true;
        m_Animator.SetTrigger("Die");
        StartCoroutine(DieRoutine());
    }

    public bool IsDead()
    {
        return m_IsDead;
    }

    IEnumerator DieRoutine()
    {
        yield return new WaitForSeconds(m_DieTime);
        bool l_HasLives = DependencyInjector.GetDependency<LifeManager>().LoseLife();
        DependencyInjector.GetDependency<GameUI>().ShowGameOver(l_HasLives);
    }

    bool CanAttachToPlatform(Collider _Collider)
    {
        float l_DotAngle = Vector3.Dot(_Collider.transform.up, Vector3.up);
        return l_DotAngle > Mathf.Cos(m_PlatformMaxAngle * Mathf.Deg2Rad);
    }

    void AttachPlatform (Collider _Collider)
    {
        m_AttachedPlatform = _Collider;
        transform.SetParent(m_AttachedPlatform.transform);
    }

    void DetachPlatform()
    {
        m_AttachedPlatform = null;
        Vector3 l_Euler = transform.rotation.eulerAngles;
        l_Euler.x = 0.0f;
        l_Euler.z = 0.0f;
        transform.rotation = Quaternion.Euler(l_Euler);
        transform.SetParent(null);
    }

    void UpdateAttachedPlatform()
    {
        if (m_AttachedPlatform != null)
        {
            Vector3 l_Euler = transform.rotation.eulerAngles;
            l_Euler.x = 0.0f;
            l_Euler.z = 0.0f;
            transform.rotation = Quaternion.Euler(l_Euler);
        }
    }

    void LateUpdate()
    {
        UpdateAttachedPlatform();
    }


}
