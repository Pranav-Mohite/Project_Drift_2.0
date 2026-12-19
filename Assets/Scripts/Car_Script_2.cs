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

public class Car_Script_2 : MonoBehaviour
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
    [Tooltip("Slide angle at full stick, in degrees. Half stick gives half the angle.")]
    [Min(1)] public float maxAngleOfDrift = 50f;
    public float angleOfDrift;

    float setAngle;
    float steeringAngle;
    float steerValue;
    float maxSpeed = 200f;
    [SerializeField] float currTurnSpeed;
    float currMoveSpeed;
    float currLatFriction;

    [SerializeField] float maxSteerValue;

    bool switchDir;

    public Vector3 forwardDirBeforeDrift;
    public Vector3 forwardDirWhileDrift;

    [Header("Handbrake")]
    public float normalGrip = 12f;
    public float handBrakeGrip = 2;
    public float driftToNormalGripTime = 3f;
    [Tooltip("Cornering force (speed x turn rate, m/s2) that starts a drift without the handbrake. Lower = slides sooner.")]
    public float breakaway = 26f;
    [Tooltip("Below this speed (m/s) only the handbrake starts a drift.")]
    public float breakawaySpeed = 30f;
    [Tooltip("Engine power at the full slide angle. 1 = the same as gripping.")]
    public float driftPower = 2f;
    [Tooltip("Slide angle at full stick while the handbrake is held mid-drift, in degrees. Higher = tighter hairpins.")]
    [Min(1)] public float handBrakeAngle = 80f;
    [Tooltip("Share of engine power left while the handbrake is held mid-drift.")]
    [Range(0, 1)] public float handBrakePower = 0.3f;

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

    Vector3 constTurnForceFL, constTurnForceFR, constTurnForceRL, constTurnForceRR;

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
        ApplyDownforce();
        ApplyMovement();
        ApplyHandBrake();
        ApplyLateralFriction();

        MoveDirection();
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
                steer = Input.GetAxisRaw("Horizontal");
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
                    steer = -Input.GetAxisRaw("Horizontal");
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

            if (steerValue * maxSteerValue < 0 && Mathf.Abs(steerValue) > 0.1f)
            {
                // Counter-steering releases the slide, then lets it build the other way.
                maxSteerValue = Mathf.Lerp(maxSteerValue, 0f, 10f * Time.deltaTime);
                if (Mathf.Abs(maxSteerValue) < 0.1f) maxSteerValue = 0.1f * Mathf.Sign(steerValue);
            }
            else if (steerValue > 0.95f && (maxSteerValue >= 0.1f))
            {
                maxSteerValue = Mathf.Lerp(maxSteerValue, 1f, 10f * Time.deltaTime);
                //Debug.Log("Right");
            }
            else if (steerValue < -0.95f && (maxSteerValue <= -0.1f))
            {
                maxSteerValue = Mathf.Lerp(maxSteerValue, -1f, 10f * Time.deltaTime);
                //Debug.Log("Left");
            }
            else if(switchDir)
            {
                float target = Mathf.Sign(steerValue);
                maxSteerValue = Mathf.Lerp(maxSteerValue, target * 1f, 0.3f * Time.deltaTime);
                //Debug.Log("switch");
            }

            //if(Mathf.Abs(maxSteerValue) > 0.925f)
            //{
            //    switchDir = true;
            //}

            //if (switchDir)
            //{
            //    float target = Mathf.Sign(steerValue);
            //    maxSteerValue = Mathf.Lerp(maxSteerValue, -target * 0.1f, Time.deltaTime);
            //}


            //else
            //    maxSteerValue = Mathf.Sign(steerValue) * 0.75f;
            //else if(steerValue > 0.5f && steerValue < 0.95f)
            //    maxSteerValue = Mathf.Lerp(maxSteerValue, 0.75f, 4f * Time.deltaTime);
            //else if (steerValue < 0.5 && steerValue > -0.95f)
            //    maxSteerValue = Mathf.Lerp(maxSteerValue, -0.75f, 4f * Time.deltaTime);

            //if(Mathf.Abs(steerValue) >= 0.95)
            //{
            //    maxSteerValue = Mathf.Lerp(maxSteerValue, 1, 2f * Time.deltaTime);
            //}
            //else
            //{
            //    maxSteerValue = Mathf.Lerp(maxSteerValue, 0.75f, 4f * Time.deltaTime);
            //}

            //maxSteerValue = Mathf.Sign(steerValue) * maxSteerValue;
        }
        else
        {
            steerValue = steer;
        }

        //Debug.Log(steerValue);

        //_______________________________________________________________

        //float reverseSteer = 1 - Mathf.Abs(steer);
        float reverseSteer = 1f;

        constTurnForceFL = suspensionPoints[0].right * maxSteerValue * reverseSteer * variableTurnL * currTurnSpeed * 100;
        constTurnForceFR = suspensionPoints[1].right * maxSteerValue * reverseSteer * variableTurnR * currTurnSpeed * 100;
                                                       
        constTurnForceRL = -suspensionPoints[2].right * maxSteerValue * reverseSteer * variableTurnL * currTurnSpeed * 100;
        constTurnForceRR = -suspensionPoints[3].right * maxSteerValue * reverseSteer * variableTurnR * currTurnSpeed * 100;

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

                // The stick sets the slide angle: steering further in fades out at that angle, then pushes back, so it settles instead of spinning.
                float stickAngle = (handBrake ? handBrakeAngle : maxAngleOfDrift) * Mathf.Max(0.2f, Mathf.Abs(steerValue));
                bool intoSlide = (maxSteerValue + steerValue) * angleOfDrift > 0;
                float hold = intoSlide ? Mathf.Clamp(1 - Mathf.Abs(angleOfDrift) / stickAngle, -1, 1) : 1;
                float front = frontWheelDriftMultiplier * hold, rear = rearWheelDriftMultiplier * hold;

                rb.AddForceAtPosition(-constTurnForceFL * front, wheelMeshes[0].position);
                rb.AddForceAtPosition(-constTurnForceFR * front, wheelMeshes[1].position);

                rb.AddForceAtPosition(constTurnForceRL * rear, wheelMeshes[2].position);
                rb.AddForceAtPosition(constTurnForceRR * rear, wheelMeshes[3].position);

                rb.AddForceAtPosition(-turnForceFL * front, wheelMeshes[0].position);
                rb.AddForceAtPosition(-turnForceFR * front, wheelMeshes[1].position);

                rb.AddForceAtPosition(turnForceRL * rear, wheelMeshes[2].position);
                rb.AddForceAtPosition(turnForceRR * rear, wheelMeshes[3].position);
            }
            else
            {
                forwardDirBeforeDrift = transform.forward.normalized;
                forwardDirWhileDrift = transform.forward.normalized;

                currTurnSpeed = turnSpeed * (1 - speed01);

                maxSteerValue = 0.1f * Mathf.Sign(steerValue);

                if(currentSpeed > 1)
                {
                    rb.AddForceAtPosition(turnForceFL, wheelMeshes[0].position);
                    rb.AddForceAtPosition(turnForceFR, wheelMeshes[1].position);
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

                moveForceRL = wheelRL * throttle * variableForceL * finalForce * 100;
                moveForceRR = wheelRR * throttle * variableForceR * finalForce * 100;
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
            // Scaled by angle, so a shallow slide is never faster than gripping.
            float power = Mathf.Lerp(1, driftPower, Mathf.Abs(angleOfDrift) / maxAngleOfDrift) * (handBrake ? handBrakePower : 1);
            rb.AddForceAtPosition(moveForceRL * power, wheelMeshes[2].position + forwardForceLoc, ForceMode.Force);
            rb.AddForceAtPosition(moveForceRR * power, wheelMeshes[3].position + forwardForceLoc, ForceMode.Force);
        }
        else
        {
            rb.AddForceAtPosition(moveForceRL, wheelMeshes[2].position + forwardForceLoc, ForceMode.Force);
            rb.AddForceAtPosition(moveForceRR, wheelMeshes[3].position + forwardForceLoc, ForceMode.Force);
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

                // Visuals
                wheel.position = hit.point + transform.up * wheelRadius;
            }
            else
            {
                groundedWheels[i] = false;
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

        // Turning too hard for the speed breaks traction. It only starts the slide; the player holds it from there.
        if (!drift && isGrounded && Mathf.Abs(steer) > 0.9f && currentSpeed > breakawaySpeed && currentSpeed * Mathf.Abs(rb.angularVelocity.y) > breakaway)
        {
            handBrake = true;
        }

        if (handBrake)
        {
            forwardDirBeforeDrift = transform.forward.normalized;

            currentGrip = handBrakeGrip;
            if (!drift) currTurnSpeed = driftTurnSpeed; // only on entry, so holding the handbrake keeps tightening the turn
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
            if (Mathf.Abs(steer) == 0)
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
        rb.AddForce(-lateralVel * currentGrip * currLatFriction, ForceMode.Acceleration);

        //if (!isGrounded) return;

        //Vector3 lateralVel = Vector3.Project(rb.linearVelocity, transform.right);

        //// Convert local-space rear offset to world-space position
        //Vector3 rearWorldPos = transform.TransformPoint(new Vector3(0f, 0f, -rearOffset));

        //rb.AddForceAtPosition(-lateralVel * currentGrip * currLatFriction, rearWorldPos, ForceMode.Acceleration);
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

        float dotProduct = 1;
        if (drift)
        {
            dotProduct = Vector3.Dot(transform.forward, moveDirection);

            if(dotProduct > 0.99f)
            {
                switchDir = true;
            }
        }
        else
        {
            switchDir = false;
        }
        //Debug.Log(dotProduct);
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
            Gizmos.DrawLine(
                wheelMeshes[0].position,
                wheelMeshes[0].position + constTurnForceFL * forceScale * frontWheelDriftMultiplier
            );

            // Front Right Wheel Steering Force
            Gizmos.DrawLine(
                wheelMeshes[1].position,
                wheelMeshes[1].position + constTurnForceFR * forceScale * frontWheelDriftMultiplier
            );

            Gizmos.DrawLine(
                wheelMeshes[2].position,
                wheelMeshes[2].position + constTurnForceRL * forceScale * rearWheelDriftMultiplier
            );

            // Front Right Wheel Steering Force
            Gizmos.DrawLine(
                wheelMeshes[3].position,
                wheelMeshes[3].position + constTurnForceRR * forceScale * rearWheelDriftMultiplier
            );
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
