using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    AudioSource countDown;
    [SerializeField] private AudioClip[] countDownClips;

    //[SerializeField] private List<GameObject> checkpointObjs = new List<GameObject>();

    public MeshRenderer redLight, yellowLight, greenLight;

    public Material redMat, yellowMat, greenMat;

    public TextMeshProUGUI scoreText, timeText, finalScoreText;

    public bool levelStart;

    public bool isPaused;

    public float playerScore, checkPointTimer;

    public float levelHighScore;

    public GameObject transitionObj_1, transitionObj_2;

    public GameObject carObj, camObj;

    public GameObject spawnedCar;

    public GameObject gameUI, endPage, timeUpPage, pauseMenu;

    public GameObject pausePanel_1, pausePanel_2;

    public GameObject highScoreText;

    public GameObject[] levelTracks;

    private Transform spawnPos;

    private bool pausePressedLastFrame;

    private int currLevel;

    public static GameManager Instance { get; private set; }

    private void Awake()
    {
        Instance = this;

        currLevel = PlayerPrefs.GetInt("level");
        Debug.Log(currLevel);
        levelTracks[currLevel - 1].SetActive(true);

        countDown = GetComponent<AudioSource>();

        levelHighScore = PlayerPrefs.GetInt("Level_" + currLevel);
    }

    void Start()
    {
        GameObject spawn = GameObject.FindGameObjectWithTag("spawn");
        spawnPos = spawn.transform;

        if(spawnPos != null)
        {
            spawnedCar =  Instantiate(carObj, spawnPos.position, spawnPos.rotation);
            Instantiate(camObj, spawnPos.position, spawnPos.rotation);

            spawnedCar.GetComponent<Rigidbody>().isKinematic = true;
        }

        transitionObj_1.LeanMoveLocalX(-700, 0.5f).setEaseInSine();
        transitionObj_2.LeanMoveLocalX(700, 0.5f).setEaseInSine();
    }

    void Update()
    {
        if (levelStart)
        {
            timeText.text = "Timer: " + checkPointTimer.ToString("F0");
            scoreText.text = "Score: " + playerScore.ToString("F0");

            if (Controller_Mapping_NIS.Instance.respawn)
            {
                RestartLevel();
            }

            bool pausePressed = Controller_Mapping_NIS.Instance.pause;
            if (pausePressed && !pausePressedLastFrame)
            {
                if (!isPaused) PauseLevel();
                else ResumeLevel();
            }
            pausePressedLastFrame = pausePressed;
        }
    }

    private IEnumerator TransitionAnim()
    {
        transitionObj_1.LeanMoveLocalX(-145, 0.5f).setEaseOutSine();
        transitionObj_2.LeanMoveLocalX(145, 0.5f).setEaseOutSine();

        yield return new WaitForSeconds(0.5f);

        transitionObj_1.LeanMoveLocalX(-700, 0.5f).setEaseInSine();
        transitionObj_2.LeanMoveLocalX(700, 0.5f).setEaseInSine();
    }

    public void Countdown()
    {
        StartCoroutine(CountDown());
    }

    private IEnumerator CountDown()
    {
        //countDown.clip = countDownClips[0];
        //countDown.Play();

        yield return new WaitForSeconds(1f);
        redLight.material = redMat;
        countDown.clip = countDownClips[0];
        countDown.Play();

        yield return new WaitForSeconds(1f);
        yellowLight.material = yellowMat;
        countDown.clip = countDownClips[0];
        countDown.Play();

        yield return new WaitForSeconds(1f);
        greenLight.material = greenMat;
        countDown.clip = countDownClips[0];
        countDown.Play();

        yield return new WaitForSeconds(1f);
        redLight.material = greenMat;
        yellowLight.material = greenMat;
        greenLight.material = greenMat;
        countDown.clip = countDownClips[1];
        countDown.Play();

        spawnedCar.GetComponent<Rigidbody>().isKinematic = false;
        levelStart = true;
    }

    public void LevelEnd()
    {
        levelStart = false;
        gameUI.SetActive(false);
        finalScoreText.text = "Score: " + Mathf.RoundToInt(playerScore).ToString("F0");
        endPage.LeanMoveLocalY(0, 1f).setEaseOutSine();

        if(playerScore > levelHighScore)
        {
            highScoreText.SetActive(true);
            PlayerPrefs.SetInt("Level_" + currLevel, (int)playerScore);
        }

        //StartCoroutine(levelEnd());
    }

    public void TimeEnd()
    {
        spawnedCar.GetComponent<Rigidbody>().isKinematic = true;
        spawnedCar.GetComponent<Car_Script_2>().soundsObj.SetActive(false);

        gameUI.SetActive(false);
        timeUpPage.LeanMoveLocalY(0, 1f).setEaseOutSine();
    }

    private IEnumerator levelEnd()
    {
        //spawnedCar.SetActive(false);
        gameUI.LeanMoveLocalY(-500, 1f).setEaseInBack();
        finalScoreText.text = "Score: " + Mathf.RoundToInt(playerScore).ToString("F0");

        yield return new WaitForSeconds(1f);

        endPage.LeanMoveLocalY(0, 1f).setEaseOutSine();
    }

    public void RestartLevel()
    {
        StartCoroutine(restartLevel());
    }

    private IEnumerator restartLevel()
    {
        transitionObj_1.LeanMoveLocalX(-145, 0.5f).setEaseOutSine().setIgnoreTimeScale(true);
        transitionObj_2.LeanMoveLocalX(145, 0.5f).setEaseOutSine().setIgnoreTimeScale(true);
        Time.timeScale = 1;
        AudioListener.pause = false;
        yield return new WaitForSeconds(0.55f);

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void PauseLevel()
    {
        StartCoroutine(pauseButton());
    }

    private IEnumerator pauseButton()
    {
        pauseMenu.LeanMoveLocalY(0, 0.5f).setEaseOutSine().setIgnoreTimeScale(true);
        yield return new WaitForSeconds(0.5f);
        isPaused = true;
        Time.timeScale = 0;
        AudioListener.pause = true;
    }

    public void NextLevel()
    {
        StartCoroutine(nextLevel());
    }

    private IEnumerator nextLevel()
    {
        currLevel++;
        PlayerPrefs.SetInt("level", currLevel);
        Debug.Log(PlayerPrefs.GetInt("level"));
        transitionObj_1.LeanMoveLocalX(-145, 0.5f).setEaseOutSine().setIgnoreTimeScale(true);
        transitionObj_2.LeanMoveLocalX(145, 0.5f).setEaseOutSine().setIgnoreTimeScale(true);
        yield return new WaitForSeconds(0.65f);

        if(currLevel > 10)
        {
            SceneManager.LoadScene(0);
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    public void ResumeLevel()
    {
        StartCoroutine(resumeButton());
    }

    private IEnumerator resumeButton()
    {
        pauseMenu.LeanMoveLocalY(-500, 0.5f).setEaseInBack().setIgnoreTimeScale(true);
        Time.timeScale = 1;
        yield return new WaitForSeconds(0.5f);
        isPaused = false;
        //spawnedCar.GetComponent<Rigidbody>().isKinematic = false;
        AudioListener.pause = false;
    }

    public void ShowControls()
    {
        pausePanel_1.SetActive(false);
        pausePanel_2.SetActive(true);
    }

    public void BackToPauseMenu()
    {
        pausePanel_1.SetActive(true);
        pausePanel_2.SetActive(false);
    }

    public void ExitLevel()
    {
        StartCoroutine(exitLevel());
    }

    private IEnumerator exitLevel()
    {
        transitionObj_1.LeanMoveLocalX(-145, 0.5f).setEaseOutSine().setIgnoreTimeScale(true);
        transitionObj_2.LeanMoveLocalX(145, 0.5f).setEaseOutSine().setIgnoreTimeScale(true);
        Time.timeScale = 1;
        AudioListener.pause = false;
        yield return new WaitForSeconds(0.5f);
        SceneManager.LoadScene(0);
    }
}
