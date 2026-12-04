
using TMPro;
using UnityEngine;
using System.Collections;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class GameplayUIController : MonoBehaviour
{
    [Header("Painéis")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject eliminationPrompt;
    [SerializeField] private GameObject resultsPanel;

    [Header("Vitoria e Derrota")]
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private GameObject defeatPanel;

    [Header("Eliminação")]
    [SerializeField] private TMP_Text eliminationTimerText;
    //[SerializeField] private float eliminationPromptDuration = 3f;

    [Header("Resultados")]
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text winnerText;
    [SerializeField] private TMP_Text totalRoundsText;
    [SerializeField] private TMP_Text totalEventsText;

    [Header("Cenas")]
    [SerializeField] private string menuScene = "Menu";
    [SerializeField] private string lobbyScene = "LobbyOff";

    [SerializeField] private GameObject rain;

    private bool isPaused;
    private bool isShowingResults;

    private bool eliminationPromptActive;
    private float eliminationPromptRemaining;

    private void OnEnable()
    {
        BombManager.OnHumanEliminated +=
            HandleHumanEliminated;

        BombManager.OnMatchEnded +=
            HandleMatchEnded;
    }

    private void OnDisable()
    {
        BombManager.OnHumanEliminated -=
            HandleHumanEliminated;

        BombManager.OnMatchEnded -=
            HandleMatchEnded;
    }

    private void Start()
    {
        Time.timeScale = 1f;

        SetPanel(pausePanel, false);
        SetPanel(eliminationPrompt, false);
        SetPanel(resultsPanel, false);

        rain.SetActive(true);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) ||
        Input.GetKeyDown(KeyCode.Tab))
            HandleEscape();

        UpdateEliminationPrompt();
    }

    private void HandleEscape()
    {
        if (isShowingResults)
            return;

        BombManager manager = BombManager.Instance;

        if (manager == null)
            return;

        if (manager.Phase ==
            BombManager.MatchPhase.WaitingToStart)
            return;

        if (manager.Phase ==
            BombManager.MatchPhase.Finished)
            return;

        if (isPaused)
            ResumeGame();
        else
            PauseGame();
    }

    public void PauseGame()
    {
        if (isPaused || isShowingResults)
            return;

        BombManager manager = BombManager.Instance;

        if (manager == null ||
            manager.Phase ==
            BombManager.MatchPhase.WaitingToStart ||
            manager.IsMatchFinished)
            return;

        isPaused = true;

        Time.timeScale = 0f;

        SetPanel(pausePanel, true);
        SetCursorVisible(true);
    }

    public void ResumeGame()
    {
        if (!isPaused)
            return;

        SetPanel(pausePanel, false);

        isPaused = false;
        Time.timeScale = 1f;
        SetCursorVisible(false);
    }

    private void HandleHumanEliminated()
    {
        if (isShowingResults)
            return;

        BombManager.Instance?.EndMatchEarly();
    }

    private void UpdateEliminationPrompt()
    {
        if (!eliminationPromptActive ||
            isShowingResults ||
            isPaused)
            return;

        eliminationPromptRemaining -= Time.deltaTime;

        UpdateEliminationTimerText();

        if (eliminationPromptRemaining <= 0f)
        {
            eliminationPromptActive = false;
            SetPanel(eliminationPrompt, false);
        }
    }

    private void UpdateEliminationTimerText()
    {
        if (eliminationTimerText == null)
            return;

        eliminationTimerText.text =
            "Desaparece em " +
            Mathf.Max(0f, eliminationPromptRemaining)
                .ToString("F1") +
            "s";
    }

    public void EndMatchNow()
    {
        if (isShowingResults)
            return;

        eliminationPromptActive = false;
        SetPanel(eliminationPrompt, false);

        BombManager.Instance?.EndMatchEarly();
    }

    private void HandleMatchEnded(BombCarrier winner)
    {
        if (isShowingResults)
            return;

        isShowingResults = true;
        eliminationPromptActive = false;
        isPaused = false;

        // Fecha os outros paineis.
        SetPanel(pausePanel, false);
        SetPanel(eliminationPrompt, false);

        // Verifica se o vencedor e o jogador humano.
        bool playerWon =
            winner != null &&
            winner.GetComponent<PlayerInputProvider>() != null;

        // Exibe o resultado correspondente.
        SetPanel(victoryPanel, playerWon);
        SetPanel(defeatPanel, !playerWon);

        StartCoroutine(ShowResultsAfterDeath());
    }

    public void ReturnToMainMenu()
    {
        if (SceneTransitionManager.Instance != null &&
            SceneTransitionManager.Instance.IsTransitioning)
            return;

        SetCursorVisible(true);
        ClearButtonSelection();

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadScene(
                menuScene,
                SceneTransitionManager.TransitionType.Vertical
            );
        }
        else
        {
            Time.timeScale = 1f;

            SceneManager.LoadScene(menuScene);
        }
    }

    public void RestartMatch()
    {
        Time.timeScale = 1f;

        // Reinicia a mesma cena e volta ao lobby.
        SceneManager.LoadScene(lobbyScene);
    }

    private void SetPanel(GameObject panel, bool active)
    {
        if (panel != null)
            panel.SetActive(active);
    }

    public void ClearButtonSelection()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void SetCursorVisible(bool visible)
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = visible;
    }

    private IEnumerator ShowResultsAfterDeath()
    {
        // Permite concluir as animacoes de morte.
        Time.timeScale = 1f;

        yield return null;

        float elapsed = 0f;

        while (elapsed < 3.5f)
        {
            bool waitingForDeath = false;

            foreach (PlayerElimination player in
                     FindObjectsOfType<PlayerElimination>())
            {
                if (player.IsDead &&
                    player.gameObject.activeInHierarchy)
                {
                    waitingForDeath = true;
                    break;
                }
            }

            if (!waitingForDeath)
                break;

            elapsed += Time.deltaTime;

            yield return null;
        }

        // Congela somente depois da animacao de morte.
        Time.timeScale = 0f;
        SetCursorVisible(true);
        ClearButtonSelection();

        // Executa a transicao vertical.
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance
                .ShowPanelVertical(resultsPanel);
        }
        else
        {
            SetPanel(resultsPanel, true);
        }
    }
}
