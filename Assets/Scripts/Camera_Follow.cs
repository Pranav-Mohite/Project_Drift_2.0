using UnityEngine;
using UnityEngine.InputSystem;

public class Camera_Follow : MonoBehaviour
{
    Car_Script_2 car;
    public Transform target;

    public float followSmooth;

    public float normalRotateSpeed;
    public float driftRotateSpeed;

    float rotateSpeed;

    public bool fixedCamera;
    public bool followCar;

    void Start()
    {
        // Isometric offset
        //offset = new Vector3(-distance, height, -distance);
        //offset = new Vector3(0, height, 0);

        GameObject carObj = GameObject.FindGameObjectWithTag("Player");
        target = carObj.transform;

        followCar = true;
        car = target.GetComponent<Car_Script_2>();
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
    }
}
