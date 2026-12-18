using System.Collections;
using UnityEngine;

public class Track_Part : MonoBehaviour
{
    public Transform endPosAndDir;
    public float yRotation;

    public bool startPrefab;

    public MeshRenderer redLight, yellowLight, greenLight;

    private void Awake()
    {
        endPosAndDir = FindChildWithTag("end");
    }

    void Start()
    {
        if (startPrefab)
        {
            StartCountDown();
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void StartCountDown()
    {
        if (GameManager.Instance == null)
            return;

        GameManager.Instance.redLight = redLight;
        GameManager.Instance.yellowLight = yellowLight;
        GameManager.Instance.greenLight = greenLight;

        GameManager.Instance.Countdown();
    }

    Transform FindChildWithTag(string tag)
    {
        foreach (Transform child in this.transform.GetComponentsInChildren<Transform>(true))
        {
            if (child.CompareTag(tag))
            {
                return child.transform;
            }
        }

        return null;
    }
}
