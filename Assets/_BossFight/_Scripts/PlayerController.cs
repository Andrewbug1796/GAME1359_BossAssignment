using System;
using Unity.VisualScripting;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    PlayerAttack playerAttack;
    public Player_Inputs playerInputs;
    [SerializeField] Animator anim;
    [SerializeField] CharacterController cc;
    [SerializeField] Transform _cam;

    [Header("Movement")]
    public float moveSpeed = 6f;
    [SerializeField] private float turnSmoothVelocity;
    public float turnSpeed = 0.1f;
    [SerializeField] Vector2 moveInput;

    [Header("Player Gravity")]
    public Transform groundCheck;
    public LayerMask groundLayer;
    public float playerGravity = -12;

    [Header("Booleans")]
    [SerializeField] private bool isGrounded;

    private void Awake()
    {
        playerInputs = new Player_Inputs();
        playerAttack = GetComponent<PlayerAttack>();
        cc = GetComponent<CharacterController>();
        anim = GetComponentInChildren<Animator>();
        _cam = Camera.main.transform;
    }

    private void OnEnable() => playerInputs.Enable();

    private void OnDisable() => playerInputs.Disable();

    private void Update()
    {
        isGrounded = Physics.CheckSphere(groundCheck.position, 0.2f, groundLayer);
        HandleInputs();
        HandleMovement();
    }
    void HandleInputs()
    {
        if(!playerAttack.isAttacking)
            moveInput = playerInputs.Player.Move.ReadValue<Vector2>();
        else
            moveInput = Vector2.zero;
    }
    void HandleMovement()
    {
        Vector3 moveDirection = new Vector3(moveInput.x, 0, moveInput.y).normalized;
        anim.SetFloat("Speed", moveDirection.magnitude, 0.15f, Time.deltaTime);
        

        float targetAngle = MathF.Atan2(moveDirection.x, moveDirection.z) * Mathf.Rad2Deg + _cam.eulerAngles.y;
        float _angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref turnSmoothVelocity, turnSpeed);
       
        Vector3 newDirection = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;

        if (moveDirection.magnitude < 0.1f)
        {
            newDirection = Vector3.zero;
        }
        else
            transform.rotation = Quaternion.Euler(0f, _angle, 0);       
        cc.Move(newDirection * moveSpeed * Time.deltaTime);

    }
}

