using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.UIElements;
using static UnityEngine.GraphicsBuffer;
using static UnityEngine.Rendering.DebugUI;

/// <summary>A copy of Car_Script_2 with real weight shift. The body leans on its springs, and each tyre pushes as hard as the weight on it.
/// That replaces the constant push on the rear wheels, which gave the original its weight in a drift.</summary>
public class Car_Script_3 : MonoBehaviour
{
    [SerializeField] Rigidbody rb;

    Vehicle_SFX_2 sfx;
    //[SerializeField] Controller_Mapping cm;

    private MaterialPropertyBlock mpb;

    public Color[] carColors;

    public GameObject soundsObj;

    public GameObject camObj;

    public GameObject carBody;

    public GameObject mainCam;

    public GameObject carLights;

    public GameObject carCanvas;

    public GameObject turnMeter;

    public Vector3 forwardForceLoc;
    public Vector3 moveDirection;

    private List<Vector3> checkPoints = new List<Vector3>();
    private List<Vector3> forwardCheckDirs = new List<Vector3>();

    public bool visualiseGizmos;

    public bool lights;

    public bool canAddCheckPoint;

    public bool isAiCar;

    public bool testLevel;

    public bool endlessLevel;

    public bool isGamepadConnected;

    public float straightRoadTime;

    bool canSpawnTrack;

    bool canBackTrack;
    int backTrackCount;
    float straightRoadTimer;
    float direction;

    [Header("Speed Curve")]
    public AnimationCurve accelerationCurve;

    //public float maxSpeed = 50f;
    public float maxForceMultiplier = 1f; // overall tuning

    [Header("Debug")]
    public float currentSpeed;
    public float speed01;

    [Header("Movement Settings")]
    public float moveSpeed = 10;
    public float reverseSpeed;
    public float stepSize;
    public float steerSpeed;
    [Tooltip("Keyboard, in a drift: how fast steering builds up while a key is held, per second. Lower = finer control.")]
    public float keySteerSpeed = 3;
    [Tooltip("Keyboard, in a drift: how fast steering eases back after letting go, per second. Lower = smoother between taps.")]
    public float keyReleaseSpeed = 3;
    public float throttleSpeed;
    public float turnSpeed = 10;
    public float driftTurnSpeed = 20;
    public float maxDriftTurnSpeed;
    public float downForce;
    public float latFriction;
    public float jumpSpeed;
    public float maxFrontMultiplier, maxRearMultiplier;
    public float frontWheelDriftMultiplier, rearWheelDriftMultiplier;
    public float variableLimitMin, variableLimitMax;
    public float pitchTorque, rollTorque;
    public float rearOffset;
    [Tooltip("Radius of the tightest circle the car can drift, in metres. Smaller = tighter. 0 = no clamp, the car can spin.")]
    [Min(0)] public float driftCircle = 18f;
    [Tooltip("Slows the car in tight drift circles: the most sideways pull allowed, in m/s2. Lower = slower small circles. 0 = off.")]
    [Min(0)] public float maxDriftPull = 35f;
    [Tooltip("Slide angle the car settles at on that circle, in degrees. Only used when Drift Circle is above 0.")]
    [Range(10f, 80f)] public float maxAngleOfDrift = 60f;
    public float angleOfDrift;

    [Header("Weight Shift")]
    [Tooltip("How far the weight sits above the tyres, in metres. Higher = the body leans more and more weight moves. The inside wheels lift from about 0.2.")]
    [Range(0f, 0.3f)] public float weightHeight = 0.14f;
    [Tooltip("How strongly the moved weight turns the car in a drift. 0 = not at all, 1 = harder to counter-steer.")]
    [Range(0f, 2f)] public float weightEffect = 0.5f;
    [Tooltip("Weight on each tyre, in newtons: front left, front right, rear left, rear right. Read only.")]
    public float[] wheelLoads = new float[4];

    [Header("Scandinavian Flick")]
    [Tooltip("How hard the tail swings round when the weight snaps back, as turning speed in rad/s. Higher = bigger slide. 0 = no flick.")]
    [Range(0f, 10f)] public float flickKick = 6f;
    [Tooltip("Slowest speed a flick works at, in m/s.")]
    [Min(0)] public float flickSpeed = 12f;
    [Tooltip("Seconds to steer back into the turn before the moved weight has settled.")]
    [Range(0.1f, 1.5f)] public float flickTime = 0.6f;

    [Tooltip("Seconds the swing takes to build up and fade. Higher = smoother and slower, lower = more of a jerk.")]
    [Range(0.05f, 1f)] public float flickSmooth = 0.6f;

    float flickSwing, flickSwingTime; // the swing under way: turning speed it adds in all (rad/s), and seconds since it began
    float flickLoad; // how hard steering away has thrown the weight: + to the left, - to the right, in m/s2
    bool flickReady;
    float lastHandBrake = -10;

    float setAngle;
    float steeringAngle;
    float steerValue;
    float keySteer;
    bool keyUp;
    float maxSpeed = 200f;
    [SerializeField] float currTurnSpeed;
    float currMoveSpeed;
    float currLatFriction;

    const float LoadTime = 0.1f; // seconds a tyre takes to feel new weight
    Vector3 lastVelocity;

    public Vector3 forwardDirBeforeDrift;
    public Vector3 forwardDirWhileDrift;

    [Header("Handbrake")]
    public float normalGrip = 12f;
    public float handBrakeGrip = 2;
    public float driftToNormalGripTime = 3f;

    public bool drift;

    bool handBrake;
    float currentGrip;

    [Header("Suspension Settings")]
    public float restLength = 0.5f;
    public float springStrength = 20000f;
    public float damperStrength = 3000f;
    public float wheelRadius = 0.25f;

    [Header("Suspension Points")]
    public Transform[] suspensionPoints;
    public Transform[] wheelMeshes;

    public Vector3[] wheelContacts;

    [Header("Effects")]
    public TrailRenderer[] trailObjs;
    public ParticleSystem[] smokeParticles;

    public float throttle, steer;
    public float pitch, roll;

    public bool reverse;

    [Header("_________________")]

    float wheelRotation;

    [SerializeField] float variableTurnL, variableTurnR;
    [SerializeField] float variableForceL, variableForceR;
    float rolledAngle;

    public bool isGrounded, isJumping, canRoll;

    public bool[] groundedWheels;

    Vector3 moveForceFL, moveForceFR, moveForceRL, moveForceRR;
    Vector3 turnForceFL, turnForceFR;
    Vector3 turnForceRL, turnForceRR;


    void Awake()
    {
        //QualitySettings.vSyncCount = 1; // sync with monitor refresh
        Application.targetFrameRate = 60;

        mpb = new MaterialPropertyBlock();
    }

    void Start()
    {

        rb = GetComponent<Rigidbody>();
        sfx = GetComponent<Vehicle_SFX_2>();
        //cm = GetComponent<Controller_Mapping>();

        //GameObject cam = Instantiate(camObj, transform.position, transform.rotation);
        //cam.GetComponent<Camera_Follow>().target = this.transform;

        GameObject c = GameObject.FindGameObjectWithTag("camFollow");
        c.GetComponent<Camera_Follow>().target = this.transform;

        Time.timeScale = 1;

        //if (Gamepad.current == null)
        //{
        //    isGamepadConnected = false;
        //}
        //else
        //{
        //    isGamepadConnected = true;
        //}

        //rb.centerOfMass = centerOfMass;

        //wheelContacts = new Vector3[4];

        mainCam = Camera.main.gameObject;


        currentGrip = normalGrip;

        currTurnSpeed = turnSpeed;
        currMoveSpeed = moveSpeed;

        straightRoadTimer = straightRoadTime;

        groundedWheels = new bool[4];

        //if (testLevel || endlessLevel)
        //{
        //    scoreMultiplier = 1;
        //    heartCount = 3;
        //    multiplierTextBox.text = "X" + scoreMultiplier.ToString("F0");
        //    scoreMultiFillBar.fillAmount = 0;
        //    rb.isKinematic = false;
        //    canSpawnTrack = true;
        //}

        //Game_Manager.Instance.spawnedCars.Add(this.gameObject);
        //Game_Manager.Instance.SetCarColors();

        //rb.isKinematic = false;
    }

    void Update()
    {
        isGamepadConnected = Controller_Mapping_NIS.Instance._gamePadConnected;

        CheckGround();
        BasicGameControls();
        ApplyJump();
    }

    private void FixedUpdate()
    {
        ApplySuspension();
        ShiftWeight();
        ApplyDownforce();
        ApplyMovement();
        ApplyHandBrake();
        ApplyLateralFriction();

        MoveDirection();
        ClampDriftCircle();
    }


    public void SetCarColor(int index)
    {
        if (index < 0 || index >= carColors.Length) return;

        var renderer = carBody.GetComponent<MeshRenderer>();

        renderer.GetPropertyBlock(mpb, 1);
        mpb.SetColor("_BaseColor", carColors[index]);
        renderer.SetPropertyBlock(mpb, 1);

        //netColorIndex.Value = globalColorIndex;
    }

    private IEnumerator AddCheckPoints()
    {
        yield return new WaitForSeconds(2f);

        if (canAddCheckPoint)
        {
            checkPoints.Add(transform.position);
            forwardCheckDirs.Add(transform.forward);

            if (checkPoints.Count > 2)
            {
                checkPoints.Remove(checkPoints[0]);
                forwardCheckDirs.Remove(forwardCheckDirs[0]);

                //checkPoints.Add(transform.position);
                //forwardCheckDirs.Add(transform.forward);
            }
        }

        StartCoroutine(AddCheckPoints());
    }

    private void BasicGameControls()
    {
        if (Input.GetKeyUp(KeyCode.Backspace))
        {
            canAddCheckPoint = false;
            backTrackCount++;
            canBackTrack = true;
            //SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            Invoke("RestartVehicle", 1f);
        }

        if (backTrackCount == 1 && canBackTrack)
        {
            rb.isKinematic = true;
            transform.position = checkPoints[0];
            transform.forward = forwardCheckDirs[0];
        }
        else if (backTrackCount == 2 && checkPoints.Count > 1 && canBackTrack)
        {
            rb.isKinematic = true;
            transform.position = checkPoints[1];
            transform.forward = forwardCheckDirs[1];
        }
    }

    /// <summary>A key is only ever -1, 0 or 1. In a drift this moves there gradually, like a thumb on a stick:
    /// taps give in-between steering. Letting go ends the drift as fast as a centred stick, but each tap starts that count again.</summary>
    public float SteerFromKey(float key)
    {
        keyUp = key == 0;
        if (drift && !keyUp) currentGrip = handBrakeGrip;
        float speed = keyUp ? keyReleaseSpeed : key * keySteer < 0 ? steerSpeed : keySteerSpeed;
        return keySteer = drift ? Mathf.MoveTowards(keySteer, key, speed * Time.fixedDeltaTime) : key;
    }

    /// <summary>For the brake lights: the handbrake, or the pedal pushed against the way the car moves.</summary>
    public bool Braking
    {
        get
        {
            if (isAiCar) return false;
            var pad = isGamepadConnected ? Controller_Mapping_NIS.Instance : null;
            float pedal = pad ? pad.throttleValue : Input.GetAxisRaw("Vertical");
            bool hand = pad ? pad.handBrake : Input.GetKey(KeyCode.Space);
            return hand || (Mathf.Abs(direction) > 1 && pedal * Mathf.Sign(direction) < -0.1f);
        }
    }

    /// <summary>A new run: Backspace must not jump to a place reached in the last one.</summary>
    public void ResetCheckPoints(Vector3 position, Vector3 forward)
    {
        CancelInvoke(nameof(RestartVehicle));
        RestartVehicle();
        checkPoints = new List<Vector3> { position };
        forwardCheckDirs = new List<Vector3> { forward };
    }

    private void RestartVehicle()
    {
        rb.isKinematic = false;
        canBackTrack = false;
        backTrackCount = 0;
    }

    private void Speedometer()
    {
        //float s = rb.linearVelocity.magnitude * 0.9f * 3.6f;
        //Debug.Log(s);

        if (testLevel || endlessLevel)
            return;

        //float sp = rb.linearVelocity.magnitude * lm.speedFactor * 3.6f;
        //lm.speed.text = sp.ToString("F0") + " km/h";

        //float currentSpeed = Mathf.Clamp(sp, 0.1f, maxSpeed);
        //// Normalize (0–1)
        //float t = currentSpeed / maxSpeed;
        //// Scale parent only on X
        //lm.speedoParent.localScale = new Vector3(t, 1f, 1f);
    }

    private void CheckGround()
    {
        isGrounded = false;

        float rayLength = restLength + wheelRadius + 0.05f;

        for (int i = 0; i < suspensionPoints.Length; i++)
        {
            if (Physics.Raycast(suspensionPoints[i].position, -transform.up, rayLength, ~0, QueryTriggerInteraction.Ignore))
            {
                isGrounded = true;
                return;
            }
        }

        //if (!isGrounded && rb.linearVelocity.magnitude < 1)
        //{
        //    rb.AddForce(downForce * Vector3.down * 100, ForceMode.Force);
        //}
    }

    private void GetWheelContactPoints()
    {
        for (int i = 0; i < 4; i++)
        {
            float rayLength = restLength + wheelRadius;
            RaycastHit hit;
            Physics.Raycast(suspensionPoints[i].position, -transform.up, out hit, rayLength);
            wheelContacts[i] = hit.point;
        }
    }

    private void ApplyMovement()
    {
        direction = Vector3.Dot(rb.linearVelocity, transform.forward);
        if (isGrounded)
        {
            //isJumping = false;

            if (!isAiCar)
            {
                if (!isGamepadConnected)
                {
                    //throttle = Input.GetAxis("Vertical");

                    float input = Input.GetAxis("Vertical");
                    throttle = Mathf.MoveTowards(throttle, input, throttleSpeed * Time.fixedDeltaTime);
                }
                else
                {
                    //throttle = cm.throttleValue;

                    //float input = cm.throttleValue;
                    float input = Controller_Mapping_NIS.Instance.throttleValue;

                    throttle = Mathf.MoveTowards(throttle, input, throttleSpeed * Time.fixedDeltaTime);
                }
            }
        }
        else if (!isGrounded && rb.linearVelocity.magnitude > 2)
        {
            //throttle = Mathf.Lerp(throttle, 0f, 0.1f * Time.fixedDeltaTime);
            //throttle = Mathf.MoveTowards(throttle, 0, Time.fixedDeltaTime);
        }
        //else
        //{
        //    rb.AddForce(Vector3.down * downForce * 100, ForceMode.Force);
        //}

        //if (!testLevel && !endlessLevel)
        //{
        //    if (lm.gameEnd)
        //    {
        //        throttle = 0;
        //        steer = 0;
        //    }
        //}

        //float targetThrottle = throttle;
        //throttle = Mathf.Lerp(throttle, targetThrottle, 3f * Time.fixedDeltaTime);
        //targetThrottle = Mathf.MoveTowards(throttle, targetThrottle, 5 * Time.deltaTime);

        if (!isAiCar)
        {
            if (!isGamepadConnected)
            {
                steer = SteerFromKey(Input.GetAxisRaw("Horizontal"));
            }
            else
            {
                //steer = cm.steerValue;
                steer = Controller_Mapping_NIS.Instance.steerValue;
            }
        }

        //Debug.Log(rb.linearVelocity);

        if (throttle > 0)
        {
            canAddCheckPoint = true;
            currMoveSpeed = moveSpeed;
        }
        else if (throttle < 0 && direction < 0)
        {
            if (!isAiCar)
            {
                if (!isGamepadConnected)
                {
                    steer = -keySteer;
                }
                else
                {
                    //steer = -cm.steerValue;
                    steer = -Controller_Mapping_NIS.Instance.steerValue;
                }
            }
            currMoveSpeed = reverseSpeed;
        }
        else
        {
            canAddCheckPoint = false;
        }

        if (!testLevel && !endlessLevel)
        {
            if (Mathf.Abs(throttle) < 0.01f && rb.linearVelocity.magnitude < 0.2f)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                return;
            }
        }
        else
        {
            if (Mathf.Abs(throttle) < 0.01f && rb.linearVelocity.magnitude < 0.2f)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                return;
            }
        }

        //________________________________JUMP_________________________________________________

        if (isJumping)
        {
            rb.AddForce(Vector3.up * jumpSpeed * 100, ForceMode.Impulse);
        }

        //________________________________STEERING_________________________________________________

        //MY CODE

        if (steer > 0.1f)
        {
            straightRoadTimer = straightRoadTime;
            variableTurnL = Mathf.Lerp(variableTurnL, variableLimitMax, 5 * Time.fixedDeltaTime);
            variableTurnR = Mathf.Lerp(variableTurnR, variableLimitMin, 5 * Time.fixedDeltaTime);

            variableForceL = Mathf.Lerp(variableForceL, variableLimitMax, 20 * Time.fixedDeltaTime);
            variableForceR = Mathf.Lerp(variableForceR, variableLimitMin, 20 * Time.fixedDeltaTime);

            if (drift)
            {
                frontWheelDriftMultiplier = Mathf.Lerp(frontWheelDriftMultiplier, 0.1f, 10 * Time.fixedDeltaTime);
                rearWheelDriftMultiplier = Mathf.Lerp(rearWheelDriftMultiplier, maxRearMultiplier, 10 * Time.fixedDeltaTime);
            }
        }
        else if (steer < -0.1f)
        {
            straightRoadTimer = straightRoadTime;
            variableTurnL = Mathf.Lerp(variableTurnL, variableLimitMin, 5 * Time.fixedDeltaTime);
            variableTurnR = Mathf.Lerp(variableTurnR, variableLimitMax, 5 * Time.fixedDeltaTime);

            variableForceL = Mathf.Lerp(variableForceL, variableLimitMin, 20 * Time.fixedDeltaTime);
            variableForceR = Mathf.Lerp(variableForceR, variableLimitMax, 20 * Time.fixedDeltaTime);

            if (drift)
            {
                frontWheelDriftMultiplier = Mathf.Lerp(frontWheelDriftMultiplier, 0.1f, 10 * Time.fixedDeltaTime);
                rearWheelDriftMultiplier = Mathf.Lerp(rearWheelDriftMultiplier, maxRearMultiplier, 10 * Time.fixedDeltaTime);
            }
        }
        else
        {
            float averageSteerLimit = (variableLimitMax + variableLimitMin) / 2;

            variableTurnL = Mathf.Lerp(variableTurnL, averageSteerLimit, 5 * Time.fixedDeltaTime);
            variableTurnR = Mathf.Lerp(variableTurnR, averageSteerLimit, 5 * Time.fixedDeltaTime);

            variableForceL = Mathf.Lerp(variableForceL, averageSteerLimit, 20 * Time.fixedDeltaTime);
            variableForceR = Mathf.Lerp(variableForceR, averageSteerLimit, 20 * Time.fixedDeltaTime);

            rb.angularVelocity = Vector3.Lerp(rb.angularVelocity, Vector3.zero, Time.deltaTime);
            //Debug.Log(rb.angularVelocity.magnitude);

            straightRoadTimer -= 1 * Time.deltaTime;

            if (rb.angularVelocity.magnitude <= 2f && straightRoadTimer <= 0)
            {
                straightRoadTimer = 0;
                rb.angularVelocity = Vector3.zero;
                //Debug.Log("Straight");
            }

            frontWheelDriftMultiplier = Mathf.Lerp(frontWheelDriftMultiplier, maxFrontMultiplier, 10 * Time.fixedDeltaTime);
            rearWheelDriftMultiplier = Mathf.Lerp(rearWheelDriftMultiplier, 0.1f, 10 * Time.fixedDeltaTime);

            //frontWheelDriftMultiplier = maxFrontMultiplier;
            //rearWheelDriftMultiplier = 0.1f;
        }

        //_______________________________________________________________

        float steerTarget = Mathf.Round(steer / stepSize) * stepSize;

        if (drift)
        {
            steerValue = Mathf.MoveTowards(steerValue, steerTarget, steerSpeed * Time.deltaTime);
        }
        else
        {
            steerValue = steer;
        }

        //Debug.Log(steerValue);

        //_______________________________________________________________

        turnForceFL = suspensionPoints[0].right * steerValue * variableTurnL * currTurnSpeed * 100;
        turnForceFR = suspensionPoints[1].right * steerValue * variableTurnR * currTurnSpeed * 100;

        turnForceRL = -suspensionPoints[2].right * steerValue * variableTurnL * currTurnSpeed * 100;
        turnForceRR = -suspensionPoints[3].right * steerValue * variableTurnR * currTurnSpeed * 100;

        if (rb.linearVelocity.magnitude > 0.5f)
        {
            if (drift)
            {
                forwardDirWhileDrift = transform.forward.normalized;

                angleOfDrift = Vector3.SignedAngle(moveDirection, forwardDirWhileDrift, Vector3.up);

                currTurnSpeed = Mathf.Lerp(currTurnSpeed, maxDriftTurnSpeed, 2 * Time.deltaTime);

                rb.AddForceAtPosition(-turnForceFL * frontWheelDriftMultiplier, Level(wheelMeshes[0].position));
                rb.AddForceAtPosition(-turnForceFR * frontWheelDriftMultiplier, Level(wheelMeshes[1].position));

                rb.AddForceAtPosition(turnForceRL * rearWheelDriftMultiplier, Level(wheelMeshes[2].position));
                rb.AddForceAtPosition(turnForceRR * rearWheelDriftMultiplier, Level(wheelMeshes[3].position));
            }
            else
            {
                forwardDirBeforeDrift = transform.forward.normalized;
                forwardDirWhileDrift = transform.forward.normalized;

                currTurnSpeed = turnSpeed * (1 - speed01);

                if(currentSpeed > 1)
                {
                    rb.AddForceAtPosition(turnForceFL, Level(wheelMeshes[0].position));
                    rb.AddForceAtPosition(turnForceFR, Level(wheelMeshes[1].position));
                }
            }

        }

        //________________________________THROTTLE_________________________________________________

        Vector3 wheelFL = suspensionPoints[0].forward;
        Vector3 wheelFR = suspensionPoints[1].forward;
        Vector3 wheelRL = suspensionPoints[2].forward;
        Vector3 wheelRR = suspensionPoints[3].forward;

        //SPEED CALCULATION
        currentSpeed = rb.linearVelocity.magnitude;
        speed01 = Mathf.Clamp01(currentSpeed / maxSpeed);

        //CURVE EVALUATION
        float curveValue = accelerationCurve.Evaluate(speed01) * maxForceMultiplier;

        if (isGrounded)
        {

            //4WD_____________________________________________________________________________________________
            //moveForceFL = wheelFL * throttle * variableForceL * currMoveSpeed * 100 / 2;
            //moveForceFR = wheelFR * throttle * variableForceR * currMoveSpeed * 100 / 2;

            //moveForceRL = wheelRL * throttle * variableForceL * currMoveSpeed * 100 / 2;
            //moveForceRR = wheelRR * throttle * variableForceR * currMoveSpeed * 100 / 2;

            //RWD_FWD_____________________________________________________________________________________________

            if (throttle != 0)
            {
                // Apply curve scaling here
                float finalForce = currMoveSpeed * curveValue;

                float left = variableForceL, right = variableForceR;
                if (drift)
                {
                    // The rear tyre with more weight on it pushes harder. In a drift that is the outside one, which keeps the slide going.
                    float rear = wheelLoads[2] + wheelLoads[3], both = left + right;
                    float lean = rear > 0 ? (wheelLoads[2] - wheelLoads[3]) / rear : 0;
                    left = both * Mathf.Clamp01(0.5f + 0.5f * lean * weightEffect);
                    right = both - left;
                }

                moveForceRL = wheelRL * throttle * left * finalForce * 100;
                moveForceRR = wheelRR * throttle * right * finalForce * 100;
                //moveForceFL = wheelFL * throttle * variableForceL * finalForce * 100;
                //moveForceFR = wheelFR * throttle * variableForceR * finalForce * 100;
            }
            else if (throttle == 0)
            {
                if (steer == 0)
                {
                    rb.angularVelocity = Vector3.zero;
                }

                moveForceRL = Vector3.Lerp(moveForceRL, Vector3.zero, 2 * Time.fixedDeltaTime);
                moveForceRR = Vector3.Lerp(moveForceRR, Vector3.zero, 2 * Time.fixedDeltaTime);
                //moveForceFL = Vector3.Lerp(moveForceFL, Vector3.zero, 2 * Time.fixedDeltaTime);
                //moveForceFR = Vector3.Lerp(moveForceFR, Vector3.zero, 2 * Time.fixedDeltaTime);
            }
        }
        else
        {
            throttle = 0;
            rb.angularVelocity = Vector3.zero;

            //moveForceFL = Vector3.Lerp(moveForceFL, Vector3.zero, 0.5f * Time.fixedDeltaTime);
            //moveForceFR = Vector3.Lerp(moveForceFR, Vector3.zero, 0.5f * Time.fixedDeltaTime);
            moveForceRL = Vector3.Lerp(moveForceRL, Vector3.zero, 0.5f * Time.fixedDeltaTime);
            moveForceRR = Vector3.Lerp(moveForceRR, Vector3.zero, 0.5f * Time.fixedDeltaTime);

            Quaternion current = transform.rotation;
            // Keep Y rotation, reset X & Z
            Quaternion target = Quaternion.Euler(0f, current.eulerAngles.y, 0f);
            transform.rotation = Quaternion.Slerp(current, target, Time.fixedDeltaTime);
        }

        //Debug.Log(moveForceL.magnitude + " " + moveForceR.magnitude);

        //rb.AddForceAtPosition(moveForceFL, wheelMeshes[0].position + forwardForceLoc, ForceMode.Force);
        //rb.AddForceAtPosition(moveForceFR, wheelMeshes[1].position + forwardForceLoc, ForceMode.Force);

        if (drift)
        {
            rb.AddForceAtPosition(moveForceRL / 1.15f, Level(wheelMeshes[2].position + forwardForceLoc), ForceMode.Force);
            rb.AddForceAtPosition(moveForceRR / 1.15f, Level(wheelMeshes[3].position + forwardForceLoc), ForceMode.Force);
        }
        else
        {
            rb.AddForceAtPosition(moveForceRL, Level(wheelMeshes[2].position + forwardForceLoc), ForceMode.Force);
            rb.AddForceAtPosition(moveForceRR, Level(wheelMeshes[3].position + forwardForceLoc), ForceMode.Force);
        }
    }

    private void ApplySuspension()
    {
        for (int i = 0; i < suspensionPoints.Length; i++)
        {
            Transform point = suspensionPoints[i];
            Transform wheel = wheelMeshes[i];
            RaycastHit hit;

            float rayLength = restLength + wheelRadius;

            if (Physics.Raycast(point.position, -transform.up, out hit, rayLength) && isGrounded)
            {
                groundedWheels[i] = true;
                // Suspension Physics
                float compression = restLength - (hit.distance - wheelRadius);
                float velocityAlongSpring = Vector3.Dot(rb.GetPointVelocity(point.position), transform.up);

                //float frontMultiplier = (i < 2) ? 2.5f : 1f;
                float springForce = ((compression * springStrength) - (velocityAlongSpring * damperStrength));


                rb.AddForceAtPosition(transform.up * springForce, point.position);
                wheelLoads[i] = Mathf.Lerp(wheelLoads[i], Mathf.Max(0, springForce), Time.fixedDeltaTime / LoadTime);

                // Visuals
                wheel.position = hit.point + transform.up * wheelRadius;
            }
            else
            {
                groundedWheels[i] = false;
                wheelLoads[i] = 0;
                wheel.position = point.position - transform.up * restLength;
            }
        }

        // Wheel Visual Rotations

        float speed = Vector3.Dot(rb.linearVelocity, transform.forward);
        wheelRotation += (speed / wheelRadius) * Mathf.Rad2Deg * Time.fixedDeltaTime;

        for (int i = 0; i < wheelMeshes.Length; i++)
        {
            if (throttle < 0 && direction < 0)
            {
                setAngle = (i < 2) ? -steerValue * 45f : 0f;
            }
            else
            {
                setAngle = (i < 2) ? steerValue * 45f : 0f;
            }

            steeringAngle = Mathf.Lerp(steeringAngle, setAngle, 5 * Time.deltaTime);

            //wheelMeshes[i].localRotation = Quaternion.Lerp(wheelMeshes[i].localRotation,
            //    Quaternion.Euler(wheelRotation, steeringAngle, 0), 5 * Time.deltaTime);


            wheelMeshes[i].localRotation = Quaternion.Euler(wheelRotation, 0, 0);

            if (i < 2)
            {
                wheelMeshes[i].localRotation = Quaternion.Euler(wheelRotation, steeringAngle, 0);
            }

        }

        //if (drift)
        //{
        //    turnMeter.transform.localPosition = Vector3.Lerp(turnMeter.transform.localPosition, new Vector3(steer * 240, 0, 0), 10 * Time.deltaTime);
        //}
    }

    /// <summary>Leans the body against the way the car speeds up, brakes or turns. The springs then carry the weight to the tyres on that side.</summary>
    void ShiftWeight()
    {
        const float Strongest = 35f; // m/s2, so a crash or a reset can't tip the car over

        Vector3 pull = Vector3.ProjectOnPlane((rb.linearVelocity - lastVelocity) / Time.fixedDeltaTime, transform.up);
        lastVelocity = rb.linearVelocity;
        if (isGrounded)
            rb.AddTorque(Vector3.Cross(transform.up * weightHeight, -Vector3.ClampMagnitude(pull, Strongest) * rb.mass));
    }

    /// <summary>The same place, level with the centre of mass, so a push there turns the car but doesn't tip it. Only ShiftWeight leans the body.</summary>
    Vector3 Level(Vector3 place) => place + Vector3.Project(rb.worldCenterOfMass - place, transform.up);

    /// <summary>How far the weight has moved to the front (+) or rear (-), in metres. 0 when the car stands still.</summary>
    float WeightForward()
    {
        float total = 0, moment = 0;
        for (int i = 0; i < 4; i++)
        {
            total += wheelLoads[i];
            moment += wheelLoads[i] * Vector3.Dot(suspensionPoints[i].position - rb.worldCenterOfMass, transform.forward);
        }
        return total > 0 ? moment / total : 0;
    }

    /// <summary>Scandinavian flick: pull the handbrake and steer away from the corner, then steer hard into it while the weight is still on the other side.
    /// The weight coming back swings the tail out and starts a drift. True in the step where that starts.</summary>
    bool Flick()
    {
        const float LeastLoad = 4f, FullKick = 5f, FullLoad = 10f; // sideways pull while steering away, in m/s2

        if (flickSwing != 0)
        {
            // Rises and falls like weight rolling across the car. Counter-steering catches it.
            flickSwingTime += Time.fixedDeltaTime;
            if (flickSwingTime < flickSmooth && isGrounded && drift && steer * flickSwing > -0.1f * Mathf.Abs(flickSwing))
            {
                float share = (1 - Mathf.Cos(flickSwingTime / flickSmooth * 2 * Mathf.PI)) / flickSmooth * Time.fixedDeltaTime;
                rb.angularVelocity += transform.up * flickSwing * share;
                return false;
            }
            flickSwing = 0;
        }

        const float SetUpSlide = 25f; // degrees; past this it is a drift of its own, and steering back is counter-steering

        if (!isGrounded || flickKick <= 0 || direction < flickSpeed || (drift && Mathf.Abs(angleOfDrift) > SetUpSlide))
        {
            flickLoad = 0;
            flickReady = false;
            return false;
        }

        if (handBrake) lastHandBrake = Time.time; // a tap before steering away counts too

        // The pull that throws the weight across, not wheelLoads: those are tiny when Weight Height is low.
        float pull = Mathf.Clamp(Vector3.Dot(rb.angularVelocity, transform.up) * direction, -FullLoad, FullLoad);
        bool steering = Mathf.Abs(steer) >= 0.5f;

        flickLoad = Mathf.MoveTowards(flickLoad, 0, FullLoad / flickTime * Time.fixedDeltaTime);
        if (steering && steer * pull > 0 && flickLoad * pull >= 0 && Mathf.Abs(pull) > Mathf.Abs(flickLoad))
            flickLoad = pull;

        // Only the handbrake sets up a flick. Lifting or braking also happens in ordinary driving, and started drifts by itself.
        float load = Mathf.Abs(flickLoad);
        flickReady = load > LeastLoad && (flickReady || Time.time - lastHandBrake < flickTime);

        if (!flickReady || Mathf.Abs(steer) < 0.9f || steer * flickLoad > 0)
            return false;

        flickSwing = Mathf.Sign(steer) * flickKick * Mathf.Min(1, load / FullKick);
        flickSwingTime = 0;
        lastHandBrake = -10; // one pull of the handbrake is one flick
        flickLoad = 0;
        flickReady = false;
        return true;
    }

    void ApplyDownforce()
    {
        for (int i = 0; i < 4; i++)
        {
            if (!groundedWheels[i])
            {
                //Debug.Log("Downforce");
                if (drift)
                {
                    rb.AddForceAtPosition(Vector3.down * downForce * 100 * 1.5f, suspensionPoints[i].position, ForceMode.Force);
                }
                else
                {
                    rb.AddForceAtPosition(Vector3.down * downForce * 100, suspensionPoints[i].position, ForceMode.Force);
                }
            }
        }
    }

    void ApplyHandBrake()
    {
        if (!isGamepadConnected)
        {
            handBrake = Input.GetKey(KeyCode.Space);
        }
        else
        {
            //handBrake = cm.handBrake;
            handBrake = Controller_Mapping_NIS.Instance.handBrake;
        }

        //float targetGrip = handBrake ? handBrakeGrip : normalGrip;

        //currentGrip = Mathf.MoveTowards(
        //    currentGrip,
        //    targetGrip,
        //    driftToNormalGripTime * Time.fixedDeltaTime
        //);

        // The original also drifts by itself at full steering over 45 m/s. On keys every tap is full steering, so not here.
        if (Flick())
        {
            handBrake = true;
        }

        if (handBrake)
        {
            forwardDirBeforeDrift = transform.forward.normalized;

            currentGrip = handBrakeGrip;
            currTurnSpeed = driftTurnSpeed;
            currLatFriction = latFriction;
            drift = true;

            if (rb.linearVelocity.magnitude > 1f && isGrounded)
            {
                foreach (ParticleSystem ps in smokeParticles)
                {
                    ps.Play();
                }
            }
            else
            {
                foreach (ParticleSystem ps in smokeParticles)
                {
                    ps.Stop();
                }
            }
        }
        else
        {
            if (Mathf.Abs(steer) == 0 || (keyUp && !isGamepadConnected))
            {
                currentGrip = Mathf.MoveTowards(currentGrip, normalGrip, driftToNormalGripTime * Time.fixedDeltaTime);
                currTurnSpeed = Mathf.MoveTowards(currTurnSpeed, turnSpeed, driftToNormalGripTime * Time.fixedDeltaTime);
                //currLatFriction = Mathf.MoveTowards(currLatFriction, 1, driftToNormalGripTime * Time.fixedDeltaTime);

                if (currentGrip >= normalGrip / 2f)
                {
                    drift = false;
                    currLatFriction = 1;
                    foreach (ParticleSystem ps in smokeParticles)
                    {
                        ps.Stop();
                    }
                }
            }
            else if (rb.linearVelocity.magnitude < 5f)
            {
                drift = false;
                currLatFriction = 1;
                foreach (ParticleSystem ps in smokeParticles)
                {
                    ps.Stop();
                }
            }
        }

        foreach (TrailRenderer tr in trailObjs)
        {
            tr.emitting = isGrounded && drift && rb.linearVelocity.magnitude > 5f;
        }
    }

    void ApplyLateralFriction()
    {
        if (!isGrounded)
            return;

        Vector3 lateralVel = Vector3.Project(rb.linearVelocity, transform.right);
        Vector3 grip = -lateralVel * currentGrip * currLatFriction;

        // In a drift the tyres hold where the weight is: on the nose when lifting off or braking (turns in), on the tail under power (straightens).
        if (drift)
            rb.AddForceAtPosition(grip * rb.mass, rb.worldCenterOfMass + transform.forward * WeightForward() * weightEffect);
        else
            rb.AddForce(grip, ForceMode.Acceleration);

        //if (!isGrounded) return;

        //Vector3 lateralVel = Vector3.Project(rb.linearVelocity, transform.right);

        //// Convert local-space rear offset to world-space position
        //Vector3 rearWorldPos = transform.TransformPoint(new Vector3(0f, 0f, -rearOffset));

        //rb.AddForceAtPosition(-lateralVel * currentGrip * currLatFriction, rearWorldPos, ForceMode.Acceleration);
    }

    void ClampDriftCircle()
    {
        if (!drift || !isGrounded || driftCircle <= 0 || rb.linearVelocity.magnitude < 1f)
            return;

        float slide = Vector3.SignedAngle(moveDirection, transform.forward, Vector3.up);
        float turn = Vector3.Dot(rb.angularVelocity, transform.up);

        // Only limit turning further into the slide, so counter-steering keeps its feel.
        if (slide * turn <= 0)
            return;

        float maxTurn = rb.linearVelocity.magnitude / driftCircle;
        float clamped = Mathf.Clamp(turn, -maxTurn, maxTurn);
        rb.angularVelocity += transform.up * (clamped - turn);

        // Near the biggest angle the car follows its nose round the circle instead of spinning.
        float follow = Mathf.InverseLerp(maxAngleOfDrift * 0.5f, maxAngleOfDrift, Mathf.Abs(slide));
        rb.linearVelocity = Quaternion.AngleAxis(clamped * follow * Mathf.Rad2Deg * Time.fixedDeltaTime, transform.up) * rb.linearVelocity;

        // The tighter the circle, the lower the speed. At most 8 m/s2, so a quick drift through a hairpin keeps its speed.
        float speed = rb.linearVelocity.magnitude, pull = speed * Mathf.Abs(clamped);
        if (maxDriftPull > 0 && pull > maxDriftPull)
            rb.linearVelocity *= 1 - Mathf.Min(3 * (1 - maxDriftPull / pull), 8 / speed) * follow * Time.fixedDeltaTime;
    }

    void ApplyJump()
    {
        //if (!isGamepadConnected)
        //{
        //    isJumping = Input.GetKey(KeyCode.LeftAlt);
        //}
        //else
        //{
        //    isJumping = cm.jump;
        //}
    }

    void MoveDirection()
    {
        Vector3 velocity = rb.linearVelocity;

        if (velocity.sqrMagnitude < 0.01f)
            return;

        Vector3 flatVel = new Vector3(velocity.x, 0f, velocity.z);

        moveDirection = flatVel.normalized;

        //float vehicleAngle = 0;
        //if (drift)
        //{
        //    vehicleAngle = Vector3.SignedAngle(transform.forward, moveDirection, Vector3.up);
        //}
        //Debug.Log(vehicleAngle);
    }

    private void OnTriggerExit(Collider other)
    {

    }

    private void OnTriggerEnter(Collider other)
    {
        if(other.tag == "target")
        {
            other.gameObject.GetComponentInChildren<ParticleSystem>().Stop();
            Destroy(other.gameObject, 2f);
        }

        if(other.tag == "finish")
        {
            rb.isKinematic = true;
            soundsObj.SetActive(false);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {

    }

    private void OnDrawGizmos()
    {
        if (!visualiseGizmos)
            return;

        //___________________________________SUSPENSION______________________________________

        if (suspensionPoints == null) return;

        for (int i = 0; i < suspensionPoints.Length; i++)
        {
            Transform point = suspensionPoints[i];
            if (!point) continue;

            float rayLength = restLength + wheelRadius;

            RaycastHit hit;
            bool grounded = Physics.Raycast(point.position, -transform.up, out hit, rayLength);

            // Suspension Ray
            Gizmos.color = grounded ? Color.green : Color.red;
            Gizmos.DrawLine(point.position, point.position - transform.up * rayLength);

            // Rest Length (yellow)
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(point.position, point.position - transform.up * restLength);

            // Hit Point & Wheel Radius
            if (grounded)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawSphere(hit.point, 0.03f);

                Gizmos.color = Color.blue;
                Gizmos.DrawWireSphere(hit.point + transform.up * wheelRadius, wheelRadius);
            }

            // Suspension Point
            Gizmos.color = Color.white;
            Gizmos.DrawSphere(point.position, 0.025f);
        }

        for (int i = 0; i < suspensionPoints.Length; i++)
        {
            if (suspensionPoints[i] == null) continue;

            // Color based on grounded state
            if (!groundedWheels[i])
            {
                Gizmos.color = Color.red;   // Airborne → downforce applied
            }
            else
            {
                Gizmos.color = Color.green; // Grounded
            }

            // Draw suspension point
            Gizmos.DrawSphere(suspensionPoints[i].position, 0.08f);

            // Draw downforce direction only when airborne
            if (!groundedWheels[i])
            {
                Gizmos.color = Color.blue;
                Vector3 dir = Vector3.down * 0.5f; // visual length
                Gizmos.DrawLine(
                    suspensionPoints[i].position,
                    suspensionPoints[i].position + dir
                );
            }
        }

        //___________________________________THROTTLE______________________________________

        if (wheelMeshes == null || wheelMeshes.Length < 4) return;

        float gizmoForceScale = 0.002f; // Visual scale only

        // Left rear wheel force
        Gizmos.color = Color.red;
        Gizmos.DrawLine(
            wheelMeshes[2].position,
            wheelMeshes[2].position + moveForceRL * gizmoForceScale
        );
        //Gizmos.DrawSphere(wheelMeshes[2].position, 0.05f);

        Gizmos.DrawLine(
            wheelMeshes[3].position,
            wheelMeshes[3].position + moveForceRR * gizmoForceScale
        );
        //Gizmos.DrawSphere(wheelMeshes[3].position, 0.05f);

        Gizmos.color = Color.blue;
        Gizmos.DrawLine(
            wheelMeshes[0].position + new Vector3(-0.1f, 0, 0),
            wheelMeshes[0].position + moveForceFL * gizmoForceScale
        );
        //Gizmos.DrawSphere(wheelMeshes[0].position, 0.05f);

        Gizmos.DrawLine(
            wheelMeshes[1].position + new Vector3(0.1f, 0, 0),
            wheelMeshes[1].position + moveForceFR * gizmoForceScale
        );
        //Gizmos.DrawSphere(wheelMeshes[1].position, 0.05f);

        //___________________________________STEERING______________________________________

        if (wheelMeshes == null || wheelMeshes.Length < 2) return;

        float forceScale = 0.02f; // visual scale only

        if (!drift)
        {
            // Front Left Wheel Steering Force
            Gizmos.color = Color.blue;
            Gizmos.DrawLine(
                wheelMeshes[0].position,
                wheelMeshes[0].position + turnForceFL * forceScale
            );
            Gizmos.DrawSphere(wheelMeshes[0].position, 0.05f);

            // Front Right Wheel Steering Force
            Gizmos.DrawLine(
                wheelMeshes[1].position,
                wheelMeshes[1].position + turnForceFR * forceScale
            );
            Gizmos.DrawSphere(wheelMeshes[1].position, 0.05f);
        }
        else
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawLine(
                wheelMeshes[0].position,
                wheelMeshes[0].position + turnForceFL * forceScale * frontWheelDriftMultiplier
            );
            //Gizmos.DrawSphere(wheelMeshes[0].position, 0.05f);

            // Front Right Wheel Steering Force
            Gizmos.DrawLine(
                wheelMeshes[1].position,
                wheelMeshes[1].position + turnForceFR * forceScale * frontWheelDriftMultiplier
            );
            //Gizmos.DrawSphere(wheelMeshes[1].position, 0.05f);

            Gizmos.DrawLine(
                wheelMeshes[2].position,
                wheelMeshes[2].position + turnForceRL * forceScale * rearWheelDriftMultiplier
            );
            //Gizmos.DrawSphere(wheelMeshes[2].position, 0.05f);

            // Front Right Wheel Steering Force
            Gizmos.DrawLine(
                wheelMeshes[3].position,
                wheelMeshes[3].position + turnForceRR * forceScale * rearWheelDriftMultiplier
            );

            Gizmos.color = Color.green;
            // Weight on each tyre
            for (int i = 0; i < 4; i++)
                Gizmos.DrawLine(wheelMeshes[i].position, wheelMeshes[i].position + transform.up * wheelLoads[i] * 0.0005f);
        }

        // Steering Direction Reference
        Gizmos.DrawLine(
            transform.position,
            transform.position + transform.right * steer
        );

        //___________________________________LATERAL______________________________________
        if (rb == null)
            return;
        Vector3 lateralVel = Vector3.Project(rb.linearVelocity, transform.right);
        Vector3 carPos = transform.position + Vector3.up * 1f;
        // 🔴 Lateral velocity (side slip direction) 
        Gizmos.color = Color.pink;
        Gizmos.DrawLine(carPos, carPos + lateralVel);
        // 🔵 Grip force applied (opposite direction) 
        Gizmos.color = Color.green;
        Gizmos.DrawLine(carPos, carPos - lateralVel * currentGrip * 0.1f);
        // ⚪ Car right direction reference 
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(carPos, carPos + transform.right);

        //___________________________________MOVE_DIRECTION______________________________________

        // Draw direction
        Gizmos.color = Color.ghostWhite;
        Gizmos.DrawRay(transform.position, moveDirection * 5f);

        //___________________________________DRIFTING_________________________________________

        //Gizmos.color = Color.pink;
        //Gizmos.DrawRay(transform.position + new Vector3(0, 1, 0), forwardDirBeforeDrift * 15f);

        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position + new Vector3(0, 1, 0), forwardDirWhileDrift * 15f);


    }
}
