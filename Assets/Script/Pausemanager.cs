using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Video; // untuk VideoPlayer

public class PauseManager : MonoBehaviour
{
    public GameObject pausePanel;
    public GameObject pauseButton;
    public GameObject resumeButton;
    public GameObject panelSettings;

    [Header("Canvas Fade")]
    public CanvasGroup currentCanvas;
    public CanvasGroup nextCanvas;
    public float fadeDuration = 1f;
    public float waitBeforeTransition = 1f;
    public Animator transition;
    public float transitionTime = 1f;

    private bool isPaused = false;

    [Header("Video + Skip")]
    public VideoPlayer videoPlayer;
    public GameObject skipButton;

    [Header("Background Settings")]
    public Image backgroundImage;
    public List<Sprite> levelBackgrounds;
    private int currentLevel = 1;

    // ------------------------------------------------------
    //  CHANGE BACKGROUND BASED ON LEVEL (WITH DELAY)
    // ------------------------------------------------------
    public void UpdateBackgroundForLevel(int level)
    {
        StartCoroutine(ChangeBackgroundWithDelay(level, 5f));
    }

    IEnumerator ChangeBackgroundWithDelay(int level, float delay)
    {
        yield return new WaitForSeconds(delay);

        currentLevel = level;

        if (backgroundImage == null || levelBackgrounds.Count == 0)
            yield break;

        int index = Mathf.Clamp(level - 1, 0, levelBackgrounds.Count - 1);
        backgroundImage.sprite = levelBackgrounds[index];
        backgroundImage.SetNativeSize();
    }

    // ------------------------------------------------------
    //  UPDATE LOOP (PAUSE TOGGLE)
    // ------------------------------------------------------
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused) ResumeGame();
            else PauseGame();
        }
    }

    public void PauseGame()
    {
        Time.timeScale = 0f;
        isPaused = true;

        if (pausePanel != null) pausePanel.SetActive(true);
        if (pauseButton != null) pauseButton.SetActive(false);

        // Pause music
        if (MusicManager.instance != null)
            MusicManager.instance.PauseMusic();
    }

    public void ResumeGame()
    {
        Time.timeScale = 1f;
        isPaused = false;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (pauseButton != null) pauseButton.SetActive(true);

        // Resume music
        if (MusicManager.instance != null)
            MusicManager.instance.UnpauseMusic();
    }

    // ------------------------------------------------------
    //  RESTART
    // ------------------------------------------------------
    public void RestartGame()
    {
        Time.timeScale = 1f;
        int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
        if (MusicManager.instance != null)
            MusicManager.instance.PlayLevelMusic(currentSceneIndex);

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // ------------------------------------------------------
    //  LOAD PLAY
    // ------------------------------------------------------
    public void LoadPlay()
    {
        if (skipButton != null)
            skipButton.SetActive(true);

        StartCoroutine(FadeCanvasAndLoadLevel(SceneManager.GetActiveScene().buildIndex + 1));
    }

    public void Settings()
    {
        Time.timeScale = 1f;
        isPaused = false;

        if (panelSettings != null) panelSettings.SetActive(true);
    }

    public void Settingsback()
    {
        Time.timeScale = 1f;
        isPaused = false;

        if (panelSettings != null) panelSettings.SetActive(false);
    }

    // ------------------------------------------------------
    //  FADE + LOAD LEVEL
    // ------------------------------------------------------
    IEnumerator FadeCanvasAndLoadLevel(int levelIndex)
    {
        if (currentCanvas != null)
            yield return StartCoroutine(FadeOutCanvas(currentCanvas, fadeDuration));

        if (nextCanvas != null)
            yield return StartCoroutine(FadeInCanvas(nextCanvas, fadeDuration));

        yield return new WaitForSeconds(waitBeforeTransition);

        if (transition != null)
            transition.SetTrigger("Start");

        yield return new WaitForSeconds(transitionTime);

        if (MusicManager.instance != null)
        {
            MusicManager.instance.PlayLevelMusic(levelIndex);
        }

        SceneManager.LoadScene(levelIndex);
    }

    IEnumerator FadeOutCanvas(CanvasGroup canvasGroup, float duration)
    {
        float startAlpha = canvasGroup.alpha;
        float time = 0f;

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, time / duration);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        canvasGroup.gameObject.SetActive(false);
    }

    IEnumerator FadeInCanvas(CanvasGroup canvasGroup, float duration)
    {
        canvasGroup.gameObject.SetActive(true);
        float time = 0f;

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, time / duration);
            yield return null;
        }

        canvasGroup.alpha = 1f;
    }

    public void SkipVideo()
    {
        Time.timeScale = 1f;

        StopAllCoroutines();

        if (videoPlayer != null)
            videoPlayer.Stop();

        if (skipButton != null)
            skipButton.SetActive(false);

        int nextIndex = SceneManager.GetActiveScene().buildIndex + 1;
        if (MusicManager.instance != null)
            MusicManager.instance.PlayLevelMusic(nextIndex);

        SceneManager.LoadScene(nextIndex);
    }
}
