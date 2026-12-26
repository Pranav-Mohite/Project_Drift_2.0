using UnityEngine;
using UnityEngine.InputSystem;

public class Camera_Follow : MonoBehaviour
{
    AnyCar car;
    public Transform target;

    public float followSmooth;

    public float normalRotateSpeed;
    public float driftRotateSpeed;

    float rotateSpeed;

    public bool fixedCamera;
    public bool followCar;

    [Header("Sense of speed")]
    [Tooltip("Speed (m/s) where the wider view is at full strength.")]
    [Min(1)] public float fastSpeed = 50;
    [Tooltip("Degrees added to the view at full strength.")]
    public float speedFov = 28;
    [Tooltip("Degrees added to the view in a drift, on top of the speed. 0 = off.")]
    [Range(0, 30)] public float driftFov = 12;
    [Tooltip("How slowly the drift view comes and goes, in seconds. The full change takes about two and a half times this.")]
    [Range(0.05f, 2)] public float driftFovTime = 0.6f;

    Camera[] cameras;
    float[] baseFov;
    Vector3[] basePos;
    float speedAmount, driftAmount, driftAmountSpeed;

    void Start()
    {
        // Isometric offset
        //offset = new Vector3(-distance, height, -distance);
        //offset = new Vector3(0, height, 0);

        GameObject carObj = GameObject.FindGameObjectWithTag("Player");
        target = carObj.transform;

        followCar = true;
        car = new AnyCar(target);

        cameras = GetComponentsInChildren<Camera>();
        baseFov = System.Array.ConvertAll(cameras, c => c.fieldOfView);
        basePos = System.Array.ConvertAll(cameras, c => c.transform.localPosition);
    }

    void Update()
    {
        if (Input.GetKeyUp(KeyCode.Alpha0))
        {
            fixedCamera = !fixedCamera;
        }
    }

    void LateUpdate()
    {
        if (followCar)
        {
            Vector3 desiredPos = target.position;

            transform.position = Vector3.Lerp(
                transform.position,
                desiredPos,
                followSmooth * Time.deltaTime
            );

            //transform.position = target.position;

            //transform.up = Vector3.Lerp(transform.up, target.up, followSmooth * Time.deltaTime);

            if (!fixedCamera)
            {
                Quaternion targetRot = Quaternion.Euler(0f, target.eulerAngles.y, 0f);

                if (car.drift)
                {
                    rotateSpeed = Mathf.Lerp(rotateSpeed, driftRotateSpeed, 2 * Time.deltaTime);
                }
                else
                {
                    rotateSpeed = Mathf.Lerp(rotateSpeed, normalRotateSpeed, 2 * Time.deltaTime);
                }

                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotateSpeed * Time.deltaTime);
            }

            //transform.rotation = target.rotation;
        }

        SpeedEffects();
    }

    void SpeedEffects()
    {
        speedAmount = Mathf.Lerp(speedAmount, Mathf.Clamp01(car.currentSpeed / fastSpeed), 4 * Time.deltaTime);
        driftAmount = Mathf.SmoothDamp(driftAmount, car.drift ? 1 : 0, ref driftAmountSpeed, driftFovTime);
        float strong = speedAmount * speedAmount; // barely there when slow, builds quickly when fast

        for (int i = 0; i < cameras.Length; i++)
        {
            float fov = baseFov[i] + speedFov * strong + driftFov * driftAmount;
            cameras[i].fieldOfView = fov;
            // Moves in as the view widens, so the car stays the same size on screen.
            cameras[i].transform.localPosition = basePos[i] * (Mathf.Tan(baseFov[i] * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad));
        }
    }
}
