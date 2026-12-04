using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

public class MarioController : MonoBehaviour, IRestartGameElement
{
    Checkpoint m_CurrentCheckpoint;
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


    public Transform m_CenterMario;
    public float m_MaxAngleToKillWithFeet = 30.0f;
    public float m_KillEnemyJumpSpeed = 8.0f;


    [Header("Punch")]
    public float m_PunchComboTime = 1.0f;
    float m_LastPunchFinishedTime = 0.0f;
    bool m_IsPunching = false;
    int m_PunchId = 0;


    [Header("Platforms")]
    public float m_PlatformMaxAngle = 30.0f;
    Collider m_AttachedPlatform;
    public float m_BridgeForce = 10.0f;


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

        if (Keyboard.current[m_JumpKeyControl].wasPressedThisFrame && m_CharacterController.isGrounded)
        {
            m_Animator.SetBool("IsJumping", true);
            m_VerticalSpeed = m_JumpSpeed;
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

        if((((l_CollisionFlags & CollisionFlags.Below) != 0) && m_VerticalSpeed< 0.0f) || ((l_CollisionFlags & CollisionFlags.Above) != 0  && m_VerticalSpeed == 0.0f))
        {
            m_VerticalSpeed = 0.0f;
        }

        m_CharacterController.Move(l_Direction);
    }
    public void RestartGame()
    {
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
    }
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Elevator") && other == m_AttachedPlatform)
        {
            DetachPlatform();
        }
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.collider.CompareTag("Bridge"))
        {
            hit.rigidbody.AddForceAtPosition(-hit.normal * m_BridgeForce, hit.point);
        }else if (hit.collider.CompareTag("Goomba"))
        {
            if (CanKillWithFeet(hit.point))
            {
                hit.collider.GetComponent<GoombaEnemy>().Kill();
                JumpOverEnemy();
            }
        }
    }

    bool CanKillWithFeet(Vector3 Point)
    {
        Vector3 l_Direction = m_CenterMario.position - Point;
        l_Direction.Normalize();
        float l_DotAngle = Vector3.Dot(l_Direction, Vector3.up);
        return m_VerticalSpeed < 0.0f && l_DotAngle > Mathf.Cos(m_MaxAngleToKillWithFeet * Mathf.Deg2Rad);

    }
    void JumpOverEnemy()
    {
        m_VerticalSpeed = m_KillEnemyJumpSpeed;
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
        if(m_AttachedPlatform != null)
        {
            m_AttachedPlatform = null;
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
