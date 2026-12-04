
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class OfflineLobbyController : MonoBehaviour
{
    [Header("Painais")]
    [SerializeField] private GameObject lobbyPanel;
    [SerializeField] private GameObject gameplayHUD;

    [Header("Gerenciador de Spawn")]
    [SerializeField] private MatchSpawner matchSpawner;

    [Header("Quantidade de IAs")]
    [SerializeField] private int minAI = 2;
    [SerializeField] private int maxAI = 8;
    [SerializeField] private TMP_Text aiAmountText;
    [SerializeField] private TMP_Text aiLimitsText;

    [Header("Selecao de Skin")]
    [SerializeField] private List<CharacterSkin> skins;
    [SerializeField] private Image characterPreview;
    [SerializeField] private TMP_Text skinNameText;

    [Header("Grade de Skins")]
    [SerializeField] private Transform skinGrid;
    [SerializeField] private SkinCardUI skinCardPrefab;

    private List<SkinCardUI> skinCards = new List<SkinCardUI>();

    [Header("Botoes")]
    [SerializeField] private Button startGameButton;
    [SerializeField] private Button increaseAIButton;
    [SerializeField] private Button decreaseAIButton;

    [Header("Cena do Menu")]
    [SerializeField] private string menuScene = "Menu";

    private int aiAmount;
    private int selectedSkinIndex;
    private int currentMaxAI;
    private bool isStarting;

    private void Start()
    {
        Time.timeScale = 1f;

        aiAmount = Mathf.Clamp(4, minAI, maxAI);
        selectedSkinIndex = 0;

        isStarting = false;

        if (lobbyPanel != null)
            lobbyPanel.SetActive(true);

        if (gameplayHUD != null)
            gameplayHUD.SetActive(false);

        GenerateSkinCards();

        //UpdateAIText();
        UpdateSkinPreview();
        RefreshAILimit();
    }

    public void IncreaseAI()
    {
        if (isStarting || currentMaxAI < minAI)
            return;

        aiAmount = Mathf.Clamp(
            aiAmount + 1,
            minAI,
            currentMaxAI
        );

        ClearButtonSelection();
        UpdateAIText();
    }

    public void DecreaseAI()
    {
        if (isStarting || currentMaxAI < minAI)
            return;

        aiAmount = Mathf.Clamp(
            aiAmount - 1,
            minAI,
            currentMaxAI
        );

        ClearButtonSelection();
        UpdateAIText();
    }

    public void NextSkin()
    {
        if (isStarting || skins.Count == 0)
            return;

        selectedSkinIndex =
            (selectedSkinIndex + 1) % skins.Count;
        
        ClearButtonSelection();
        UpdateSkinPreview();
    }

    public void PreviousSkin()
    {
        if (isStarting || skins.Count == 0)
            return;

        selectedSkinIndex =
            (selectedSkinIndex - 1 + skins.Count)
            % skins.Count;

        ClearButtonSelection();
        UpdateSkinPreview();
    }

    private void UpdateAIText()
    {
        bool canStart =
            !isStarting &&
            currentMaxAI >= minAI &&
            aiAmount >= minAI &&
            aiAmount <= currentMaxAI;

        if (aiAmountText != null)
            aiAmountText.text = aiAmount.ToString();

        if (aiLimitsText != null)
        {
            aiLimitsText.text =
                currentMaxAI >= minAI
                ? "Min. " + minAI +
                  " | Max. " + currentMaxAI + " IAs"
                : "Skins ou spawns insuficientes";
        }

        if (increaseAIButton != null)
        {
            increaseAIButton.interactable =
                canStart && aiAmount < currentMaxAI;
        }

        if (decreaseAIButton != null)
        {
            decreaseAIButton.interactable =
                canStart && aiAmount > minAI;
        }

        if (startGameButton != null)
            startGameButton.interactable = canStart;
    }

    private void UpdateSkinPreview()
    {
        if (skins.Count == 0)
            return;

        CharacterSkin skin = skins[selectedSkinIndex];

        if (skin == null)
            return;

        if (characterPreview != null)
        {
            characterPreview.sprite = skin.characterSprite;
            characterPreview.color = skin.characterColor;
        }

        if (skinNameText != null)
            skinNameText.text = skin.skinName;

        RefreshAILimit();
        UpdateSkinSelection();
    }

    public void SelectSkin(int index)
    {
        if (isStarting)
            return;

        if (index < 0 || index >= skins.Count)
            return;

        if (skins[index] == null)
            return;

        selectedSkinIndex = index;

        
        UpdateSkinPreview();
    }

    private void UpdateSkinSelection()
    {
        int cardIndex = 0;

        for (int i = 0; i < skins.Count; i++)
        {
            if (skins[i] == null)
                continue;

            if (cardIndex >= skinCards.Count)
                break;

            skinCards[cardIndex].SetSelected(
                i == selectedSkinIndex
            );

            cardIndex++;
        }
    }

    private void GenerateSkinCards()
    {
        if (skinGrid == null || skinCardPrefab == null)
        {
            Debug.LogError("SkinGrid nao configurado.");
            return;
        }

        foreach (Transform child in skinGrid)
            Destroy(child.gameObject);

        skinCards.Clear();

        for (int i = 0; i < skins.Count; i++)
        {
            if (skins[i] == null)
                continue;

            SkinCardUI card = Instantiate(
                skinCardPrefab,
                skinGrid
            );

            card.Setup(skins[i], i, this);

            skinCards.Add(card);
        }
    }

    private void RefreshAILimit()
    {
        currentMaxAI = 0;

        if (matchSpawner != null &&
            skins != null &&
            selectedSkinIndex >= 0 &&
            selectedSkinIndex < skins.Count)
        {
            CharacterSkin selectedSkin =
                skins[selectedSkinIndex];

            currentMaxAI = Mathf.Min(
                maxAI,
                matchSpawner.GetMaxAIAmount(selectedSkin)
            );
        }

        if (currentMaxAI >= minAI)
        {
            aiAmount = Mathf.Clamp(
                aiAmount,
                minAI,
                currentMaxAI
            );
        }
        else
        {
            aiAmount = currentMaxAI;
        }

        UpdateAIText();
    }

    public void StartGame()
    {
        if (isStarting)
            return;

        RefreshAILimit();

        if (currentMaxAI < minAI ||
            aiAmount < minAI ||
            aiAmount > currentMaxAI)
        {
            Debug.LogWarning(
                "Quantidade de adversarios invalida."
            );

            return;
        }

        if (skins.Count == 0 ||
            selectedSkinIndex >= skins.Count)
        {
            Debug.LogError("Nenhuma skin configurada.");
            return;
        }

        CharacterSkin selectedSkin =
            skins[selectedSkinIndex];

        if (selectedSkin == null)
        {
            Debug.LogError("Skin inv�lida.");
            return;
        }

        if (matchSpawner == null)
        {
            Debug.LogError("MatchSpawner n�o configurado.");
            return;
        }

        bool started = matchSpawner.BeginMatch(
            aiAmount,
            selectedSkin,
            HandleMatchInitialized
        );

        if (started)
        {
            isStarting = true;
            UpdateAIText();
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
        
        ClearButtonSelection();
    }

    private void HandleMatchInitialized(bool success)
    {
        isStarting = false;

        if (!success)
        {
            Debug.LogError(
                "N�o foi poss�vel iniciar a partida."
            );
            
            RefreshAILimit();

            return;
        }

        if (gameplayHUD != null)
            gameplayHUD.SetActive(true);

        if (lobbyPanel != null)
            lobbyPanel.SetActive(false);
    }


    private void ClearButtonSelection()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public void BackToMenu()
    {
        if (isStarting)
            return;

        Time.timeScale = 1f;
        SceneManager.LoadScene(menuScene);

        ClearButtonSelection();
    }
}