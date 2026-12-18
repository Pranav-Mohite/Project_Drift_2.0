using UnityEngine;

public class Vehicle_SFX_2 : MonoBehaviour
{
    Rigidbody rb;
    Car_Script_2 cs;

    [Header("Global Settings")]
    public bool halfAllVolumes = false; // The new toggle
    private float masterVol => halfAllVolumes ? 0.15f : 1.0f;

    [Header("Engine Loops (Quattro)")]
    public AudioSource idleSource;
    public AudioSource lowSource;
    public AudioSource midSource;
    public AudioSource highSource;
    public AudioSource baseRevSource; // Place 'generalen_rev' here

    [Header("Tire Effects")]
    public AudioSource skidSource; // Assign a looping skid clip here
    public float skidIntensityMult = 0.5f; // How sensitive the sound is to sliding

    [Header("Mix Settings")]
    public float engineDuckingStrength = 0.4f; // How much to quiet the engine during skids (0 to 1)
    private float _skidIntensity;

    [Header("One-Shot Effects")]
    public AudioSource oneShotSource;
    public AudioClip[] backfireClips;
    public AudioClip[] flutterClips;
    public AudioClip gearShiftClip;

    public ParticleSystem[] backfireParticles;

    [Header("Settings")]
    public float topSpeed = 200f;
    public int totalGears = 6;

    [SerializeField] private float _currentRPM;
    [SerializeField] private float _lastThrottle;
    private int _currentGear = 1;

    float throttleInput;
    float speedKmh;

    void Start()
    {

        cs = GetComponent<Car_Script_2>();
        rb = GetComponent<Rigidbody>();

        SetupSources();
    }

    void SetupSources()
    {
        AudioSource[] loops = { idleSource, lowSource, midSource, highSource, skidSource };
        foreach (var source in loops)
        {
            if (source != null)
            {
                source.volume = 0;
                source.loop = true;
                source.spatialBlend = 1.0f; // 3D Sound
                source.Play();
            }
        }
    }

    void Update()
    {
        // 1. RAW input for frame-perfect release detection

        if (Controller_Mapping_NIS.Instance._gamePadConnected)
        {
            //throttleInput = cm.throttleRaw;
            throttleInput = Controller_Mapping_NIS.Instance.throttleRaw;
        }
        else
        {
            throttleInput = Input.GetAxisRaw("Vertical");
        }
        speedKmh = rb.linearVelocity.magnitude * 3.6f;

        //throttleInput = cs.netThrottle.Value;
        //speedKmh = cs.netSpeed.Value * 3.6f;

        // 2. DETECT RELEASE: Was pressing (>0.5) and now I'm not (<=0)
        if (_lastThrottle > 0.6f && throttleInput <= 0f && cs.isGrounded)
        {
            //TriggerExhaustEffects();
        }

        // 3. Update memory for next frame
        _lastThrottle = throttleInput;

        // 4. Update Engine State
        CalculateEngineState(speedKmh, throttleInput);
        UpdateEngineBlending();

        UpdateSkidSound();
    }

    void UpdateSkidSound()
    {
        if (skidSource == null) return;

        Vector3 localVelocity = transform.InverseTransformDirection(rb.linearVelocity);

        //Vector3 localVelocity = transform.InverseTransformDirection(cs.netSpeed.Value * transform.forward);

        float lateralSlip = Mathf.Abs(localVelocity.x);

        if (cs.isGrounded && cs.drift && speedKmh > 5f)
        {
            _skidIntensity = Mathf.Clamp01((lateralSlip * skidIntensityMult) / 2);

            float lerpSpeed = (_skidIntensity > skidSource.volume) ? 15f : 5f;
            skidSource.volume = Mathf.Lerp(skidSource.volume, _skidIntensity * masterVol, Time.deltaTime * lerpSpeed);

            skidSource.pitch = Mathf.Lerp(0.8f, 1.2f, _skidIntensity);
        }
        else
        {
            _skidIntensity = 0;
            skidSource.volume = Mathf.Lerp(skidSource.volume, 0, Time.deltaTime * 10f);
        }

        //if (skidSource == null) return;

        //bool drifting =
        //    cs.netGrounded.Value &&
        //    cs.netDrift.Value &&
        //    speedKmh > 10f;

        //if (drifting)
        //{
        //    float intensity = Mathf.InverseLerp(10f, 150f, speedKmh);

        //    skidSource.volume = Mathf.Lerp(
        //        skidSource.volume,
        //        intensity * masterVol,
        //        Time.deltaTime * 10f
        //    );

        //    skidSource.pitch = Mathf.Lerp(0.9f, 1.2f, intensity);
        //}
        //else
        //{
        //    skidSource.volume = Mathf.Lerp(
        //        skidSource.volume,
        //        0f,
        //        Time.deltaTime * 10f
        //    );
        //}
    }

    void CalculateEngineState(float speed, float throttle)
    {
        float gearRange = topSpeed / totalGears;
        int targetGear = Mathf.Clamp(Mathf.FloorToInt(speed / gearRange) + 1, 1, totalGears);

        if (targetGear != _currentGear)
        {
            _currentGear = targetGear;
            oneShotSource.PlayOneShot(gearShiftClip, 0.1f);
        }

        float speedInGear = speed % gearRange;
        float rpmFactor = speedInGear / gearRange;

        // Target RPM rises with speed if gas is down, drops if not
        float targetRPM = (throttle > 0) ? Mathf.Lerp(0.3f, 1.0f, rpmFactor) : 0.05f;
        _currentRPM = Mathf.MoveTowards(_currentRPM, targetRPM, Time.deltaTime * 2.5f);
    }

    void UpdateEngineBlending()
    {
        float enginePitch = 0.7f + (_currentRPM * 0.8f);
        idleSource.pitch = lowSource.pitch = midSource.pitch = highSource.pitch = enginePitch;

        // Calculate Ducking: 1.0 = normal volume, 0.6 = engine gets quieter during skid
        float duckingAmount = 1.0f - (_skidIntensity * engineDuckingStrength);

        // Multiplying all final volumes by masterVol
        float finalMod = duckingAmount * masterVol;

        // Apply the duckingAmount to all engine loops
        idleSource.volume = Mathf.Clamp01(1f - (_currentRPM * 5f)) * finalMod;
        lowSource.volume = Mathf.Clamp01(1f - Mathf.Abs((_currentRPM - 0.25f) * 4f)) * finalMod;
        midSource.volume = Mathf.Clamp01(1f - Mathf.Abs((_currentRPM - 0.6f) * 4f)) * finalMod;
        highSource.volume = Mathf.Clamp01((_currentRPM - 0.5f) * 2f) * finalMod;
    }

    void TriggerExhaustEffects()
    {
        // Only trigger if we released gas while RPM was high enough
        if (_currentRPM > 0.55f)
        {
            int x = Random.Range(0, 2);

            if (backfireClips.Length > 0 && x == 1)
            {
                oneShotSource.PlayOneShot(backfireClips[Random.Range(0, backfireClips.Length)], 1f);
                foreach (ParticleSystem backfire in backfireParticles)
                {
                    if (backfire != null)
                    {
                        backfire.Play();
                    }
                }
            }

            if (flutterClips.Length > 0)
            {
                Invoke(nameof(PlayFlutter), 0.15f);
            }
        }
    }

    void PlayFlutter() => oneShotSource.PlayOneShot(flutterClips[Random.Range(0, flutterClips.Length)], 0.7f);
}
