using UnityEngine;
using UnityEngine.UI;

public class SkinCardUI : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Button button;
    [SerializeField] private Image characterIcon;
    [SerializeField] private GameObject selectionBorder;

    public void Setup(
        CharacterSkin skin,
        int index,
        OfflineLobbyController lobby)
    {
        characterIcon.sprite = skin.characterSprite;
        characterIcon.color = skin.characterColor;

        button.onClick.RemoveAllListeners();

        button.onClick.AddListener(
            () => lobby.SelectSkin(index)
        );

        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        if (selectionBorder != null)
            selectionBorder.SetActive(selected);
    }
}