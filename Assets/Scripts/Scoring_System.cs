using System.Linq;
using UnityEngine;

public class Scoring_System : MonoBehaviour
{
    Car_Script_2 car;

    public Transform frontPos, backPos;

    public bool[] frontRays, backRays;

    public float timeBetnCheckpoints;

    public float checkPointTimer;

    public float scoreMultiplier;
    public float score;

    public float rayDistance = 5f;
    public LayerMask hitLayers;

    private Vector3[] frontDirs, backDirs;

    private float[] frontRayDist, backRayDist;

    private bool frontDetected, backDetected;

    private void Awake()
    {
        car = GetComponent<Car_Script_2>();
    }

    void Start()
    {
        scoreMultiplier = 1;

        frontDirs = new Vector3[]
        {
            new Vector3(-1, 0, 0),                            // -90°
            new Vector3(-0.9238795f, 0f, 0.3826834f),         // -67.5°
            new Vector3(-1, 0, 1).normalized,                 // -45°
            new Vector3(-0.3826834f, 0f, 0.9238795f),         // -22.5°
            new Vector3(0, 0, 1),                             // 0°
            new Vector3(0.3826834f, 0f, 0.9238795f),          // 22.5°
            new Vector3(1, 0, 1).normalized,                  // 45°
            new Vector3(0.9238795f, 0f, 0.3826834f),          // 67.5°
            new Vector3(1, 0, 0)                              // 90°
        };

        backDirs = new Vector3[]
        {
            new Vector3(-1, 0, 0),                            // 90°
            new Vector3(0.9238795f, 0f, -0.3826834f),         // 67.5°
            new Vector3(1, 0, -1).normalized,                 // 45°
            new Vector3(0.3826834f, 0f, -0.9238795f),         // 22.5°
            new Vector3(0, 0, -1),                            // 0°
            new Vector3(-0.3826834f, 0f, -0.9238795f),        // -22.5°
            new Vector3(-1, 0, -1).normalized,                // -45°
            new Vector3(-0.9238795f, 0f, -0.3826834f),        // -67.5°
            new Vector3(1, 0, 0)                              // -90°
        };

        frontRays = new bool[frontDirs.Length];
        backRays = new bool[backDirs.Length];
        frontRayDist = new float[frontRays.Length];
        backRayDist = new float[backDirs.Length];

        checkPointTimer = timeBetnCheckpoints;
    }

    void Update()
    {
        CheckTrackWallsDistance();
        CalculateScore();
        CheckForCheckpoints();
    }

    private void CalculateScore()
    {
        foreach(bool fr in frontRays)
        {
            frontDetected = false;

            if (fr == true)
            {
                frontDetected = true;
            }
        }

        foreach (bool fr in backRays)
        {
            backDetected = false;

            if (fr == true)
            {
                backDetected = true;
            }
        }

        if (car.drift)
        {
            float front = frontRayDist.Max();
            float back = backRayDist.Max();

            if (front > back)
                scoreMultiplier = front;
            else
                scoreMultiplier = back;

            //Debug.Log(scoreMultiplier);

            if(scoreMultiplier >= 1 && scoreMultiplier < 9)
            {
                score += scoreMultiplier * Time.deltaTime;
            }
        }
        else
        {
            scoreMultiplier = 1;
        }

        GameManager.Instance.playerScore = score;
    }

    private void CheckTrackWallsDistance()
    {
        for(int  i = 0; i < frontDirs.Length; i++)
        {
            Vector3 worldDir = frontPos.TransformDirection(frontDirs[i]);

            RaycastHit hit;
            if (Physics.Raycast(frontPos.position, worldDir, out hit, rayDistance, hitLayers))
            {
                Color rayColor = Color.yellow;
                frontRayDist[i] = rayDistance - hit.distance;

                Debug.DrawRay(frontPos.position, worldDir * hit.distance, rayColor);
            }
            else
            {
                frontRays[i] = false;
                Debug.DrawRay(frontPos.position, worldDir * rayDistance, Color.red);
            }
        }

        for (int i = 0; i < backDirs.Length; i++)
        {
            Vector3 worldDir = backPos.TransformDirection(backDirs[i]);

            RaycastHit hit;
            if (Physics.Raycast(backPos.position, worldDir, out hit, rayDistance, hitLayers))
            {
                Color rayColor = Color.yellow;
                backRayDist[i] = rayDistance - hit.distance;

                Debug.DrawRay(backPos.position, worldDir * hit.distance, rayColor);
            }
            else
            {
                backRays[i] = false;
                Debug.DrawRay(backPos.position, worldDir * rayDistance, Color.red);
            }
        }
    }

    private void CheckForCheckpoints()
    {
        if (GameManager.Instance.levelStart && !GameManager.Instance.isPaused)
        {
            checkPointTimer -= 1 * Time.deltaTime;

            GameManager.Instance.checkPointTimer = checkPointTimer;

            if(checkPointTimer <= 0)
            {
                GameManager.Instance.levelStart = false;
                GameManager.Instance.TimeEnd();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if(other.tag == "checkpoint")
        {
            checkPointTimer = timeBetnCheckpoints;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("walls"))
        {
            score -= 5;

            if(score <= 0)
            {
                score = 0;
            }
        }
    }
}
