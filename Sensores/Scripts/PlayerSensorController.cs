using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerSensorController : MonoBehaviour
{
    [Header("Movimiento")]
    public float speed = 5f;
    public float deadZone = 0.1f;
    public float gravity = 9.81f;

    [Header("Brujula")]
    public float rotationSpeed = 5f;
    public float compassOffset = 0f;

    [Header("GPS")]
    public bool useGPS = true;

    public float minLatitude = 28.4800f;
    public float maxLatitude = 28.4810f;
    public float minLongitude = -16.3200f;
    public float maxLongitude = -16.3190f;

    public float timeToDeath = 5f;

    [Header("Simulacion GPS en el editor")]
    public float simulatedLatitude = 28.4805f;
    public float simulatedLongitude = -16.3195f;

    [Header("Salto")]
    public float jumpThreshold = 0.8f;
    public float jumpForce = 5f;
    public float jumpCooldown = 1f;

    private CharacterController controller;
    private Animator animator;

    private Accelerometer accelerometer;
    private LinearAccelerationSensor linearSensor;

    private Vector2 movement;
    private Vector3 neutralAcceleration;

    private float verticalVelocity;
    private float outsideTime;
    private float lastJumpTime = -10f;

    private bool isDead;
    private bool calibrated;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();

        Screen.orientation = ScreenOrientation.LandscapeLeft;

        if (!Application.isEditor)
        {
            Input.location.Start();
            Input.compass.enabled = true;

            accelerometer = Accelerometer.current;

            if (accelerometer != null)
                InputSystem.EnableDevice(accelerometer);

            linearSensor = LinearAccelerationSensor.current;

            if (linearSensor != null)
                InputSystem.EnableDevice(linearSensor);
        }
    }

    void Update()
    {
        UpdateCompass();

        bool canMove = CheckGPS();

        movement = Vector2.zero;

        if (canMove && !isDead)
        {
            ReadAccelerometer();
            CheckActions();
        }

        UpdateAnimations();
        MoveCharacter();
    }

    // ========================================
    // BRUJULA
    // ========================================

    void UpdateCompass()
    {
        if (Application.isEditor || isDead)
            return;

        if (Input.location.status != LocationServiceStatus.Running)
            return;

        float heading = Input.compass.trueHeading;

        Quaternion targetRotation = Quaternion.Euler(
            0f,
            -heading + compassOffset,
            0f
        );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            Time.deltaTime * rotationSpeed
        );
    }

    // ========================================
    // ACELEROMETRO
    // ========================================

    void ReadAccelerometer()
    {
        // Movimiento mediante teclado en el editor
        if (Application.isEditor)
        {
            movement.x = Input.GetAxisRaw("Horizontal");
            movement.y = Input.GetAxisRaw("Vertical");

            movement = Vector2.ClampMagnitude(movement, 1f);
            return;
        }

        if (accelerometer == null)
            return;

        Vector3 acceleration =
            accelerometer.acceleration.ReadValue();

        // Calibrar la posicion inicial del movil
        if (!calibrated)
        {
            if (acceleration.sqrMagnitude < 0.1f)
                return;

            neutralAcceleration = acceleration;
            calibrated = true;
        }

        acceleration -= neutralAcceleration;

        float x = ApplyDeadZone(acceleration.x);
        float z = ApplyDeadZone(-acceleration.z);

        movement = Vector2.ClampMagnitude(
            new Vector2(x, z),
            1f
        );
    }

    float ApplyDeadZone(float value)
    {
        if (Mathf.Abs(value) < deadZone)
            return 0f;

        return value;
    }

    // ========================================
    // MOVIMIENTO Y GRAVEDAD
    // ========================================

    void MoveCharacter()
    {
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity -= gravity * Time.deltaTime;

        Vector3 direction = new Vector3(
            movement.x * speed,
            verticalVelocity,
            movement.y * speed
        );

        controller.Move(direction * Time.deltaTime);
    }

    // ========================================
    // ANIMACIONES
    // ========================================

    void UpdateAnimations()
    {
        Vector3 worldDirection = new Vector3(
            movement.x,
            0f,
            movement.y
        );

        Vector3 localDirection =
            transform.InverseTransformDirection(worldDirection);

        animator.SetFloat("InputX", localDirection.x);
        animator.SetFloat("InputY", localDirection.z);
    }

    // ========================================
    // GPS REAL Y SIMULADO
    // ========================================

    bool CheckGPS()
    {
        if (!useGPS)
            return true;

        float latitude;
        float longitude;

        // Coordenadas simuladas en Unity
        if (Application.isEditor)
        {
            latitude = simulatedLatitude;
            longitude = simulatedLongitude;
        }
        // Coordenadas reales en Android
        else
        {
            if (Input.location.status != LocationServiceStatus.Running)
                return false;

            latitude = Input.location.lastData.latitude;
            longitude = Input.location.lastData.longitude;
        }

        bool inside =
            latitude >= minLatitude &&
            latitude <= maxLatitude &&
            longitude >= minLongitude &&
            longitude <= maxLongitude;

        // Fuera de la zona permitida
        if (!inside)
        {
            outsideTime += Time.deltaTime;

            animator.ResetTrigger("Attack");
            animator.ResetTrigger("Jump");

            if (!isDead)
            {
                animator.SetFloat("InputX", 0f);
                animator.SetFloat("InputY", 0f);

                if (outsideTime >= timeToDeath)
                {
                    isDead = true;
                    animator.SetTrigger("Death");
                }
                else if (!animator
                    .GetCurrentAnimatorStateInfo(0)
                    .IsName("RFA_Movement"))
                {
                    animator.Play("RFA_Movement");
                }
            }

            return false;
        }

        // Dentro de la zona permitida
        outsideTime = 0f;

        // Revivir al regresar a la zona
        if (isDead)
        {
            isDead = false;

            animator.ResetTrigger("Death");
            animator.SetFloat("InputX", 0f);
            animator.SetFloat("InputY", 0f);
            animator.SetTrigger("Revive");

            return false;
        }

        return true;
    }

    // ========================================
    // ATAQUE Y SALTO
    // ========================================

    void CheckActions()
    {
        if (!animator.GetCurrentAnimatorStateInfo(0)
            .IsName("RFA_Movement"))
            return;

        if (animator.IsInTransition(0))
            return;

        // Controles para el editor
        if (Application.isEditor)
        {
            if (Input.GetMouseButtonDown(0))
                animator.SetTrigger("Attack");

            else if (Input.GetKeyDown(KeyCode.Space))
                Jump();

            return;
        }

        // Ataque al tocar la pantalla
        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch
                .press.wasPressedThisFrame)
        {
            animator.SetTrigger("Attack");
            return;
        }

        // Salto mediante aceleracion vertical
        if (linearSensor != null)
        {
            Vector3 acceleration =
                linearSensor.acceleration.ReadValue();

            if (acceleration.y > jumpThreshold)
                Jump();
        }
    }

    void Jump()
    {
        if (!controller.isGrounded)
            return;

        if (Time.time - lastJumpTime < jumpCooldown)
            return;

        verticalVelocity = jumpForce;
        lastJumpTime = Time.time;

        animator.SetTrigger("Jump");
    }

    void OnDestroy()
    {
        if (accelerometer != null)
            InputSystem.DisableDevice(accelerometer);

        if (linearSensor != null)
            InputSystem.DisableDevice(linearSensor);

        if (!Application.isEditor)
        {
            Input.compass.enabled = false;
            Input.location.Stop();
        }
    }
}