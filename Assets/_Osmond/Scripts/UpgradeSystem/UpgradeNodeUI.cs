using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class UpgradeNodeUI : MonoBehaviour
{
    [Header("Upgrade Data & Tree")]
    [SerializeField]
    private SO_Upgrade upgradeData;

    [SerializeField]
    private ResearchTree researchTree;

    [Header("UI References")]
    [SerializeField]
    private Button upgradeButton;

    [SerializeField]
    private Image stateBackground;

    [SerializeField]
    private Image iconImage;

    [SerializeField]
    private TMP_Text upgradeText;

    [SerializeField]
    private TMP_Text costText;

    [SerializeField]
    private ParticleSystem unlockParticles;

    [SerializeField]
    private AudioSource successAudioSource;

    [SerializeField]
    private AudioSource failAudioSource;

    [Header("State Colors")]
    [SerializeField]
    private Color unlockedColor = new Color(0.980f, 0.800f, 0.082f, 1f);

    [SerializeField]
    private Color availableColor = new Color(0.231f, 0.510f, 0.965f, 1f);

    [SerializeField]
    private Color tooExpensiveColor = new Color(0.800f, 0.300f, 0.300f, 1f);

    [SerializeField]
    private Color lockedColor = new Color(0.278f, 0.333f, 0.412f, 1f);

    private void Awake()
    {
        if (researchTree == null)
            researchTree = GetComponentInParent<ResearchTree>();

        if (upgradeButton == null)
            upgradeButton = GetComponentInChildren<Button>();

        if (upgradeButton != null)
            upgradeButton.onClick.AddListener(OnUpgradeClicked);
    }

    private void OnEnable()
    {
        if (researchTree != null)
            researchTree.OnUpgradeUnlocked.AddListener(RefreshUI);

        RefreshUI();
    }

    private void OnDisable()
    {
        if (researchTree != null)
            researchTree.OnUpgradeUnlocked.RemoveListener(RefreshUI);
    }

    private void OnDestroy()
    {
        if (upgradeButton != null)
            upgradeButton.onClick.RemoveListener(OnUpgradeClicked);
    }

    private void OnUpgradeClicked()
    {
        if (researchTree == null || upgradeData == null) return;

        bool success = researchTree.TryUnlockNode(upgradeData);

        if (success)
        {
            if (successAudioSource != null) successAudioSource.Play();
            if (unlockParticles != null) unlockParticles.Play();
        }
        else
        {
            if (failAudioSource != null) failAudioSource.Play();
        }
    }

    public void RefreshUI()
    {
        if (upgradeData == null || researchTree == null) return;

        bool hasIcon = upgradeData.Icon != null;

        if (iconImage != null)
        {
            iconImage.sprite = upgradeData.Icon;
            iconImage.gameObject.SetActive(hasIcon);
        }

        bool canInteract;
        Color targetColor;
        string statusLine;
        string costLine;

        if (researchTree.IsUnlocked(upgradeData))
        {
            canInteract = false;
            targetColor = unlockedColor;
            statusLine = "Unlocked";
            costLine = "Unlocked";
        }
        else if (!researchTree.ArePrerequisitesMet(upgradeData))
        {
            canInteract = false;
            targetColor = lockedColor;
            statusLine = "Locked";
            costLine = $"{upgradeData.DubloonCost} Dubloons";
        }
        else if (researchTree.CanUnlockNode(upgradeData))
        {
            canInteract = true;
            targetColor = availableColor;
            statusLine = $"{upgradeData.DubloonCost} Dubloons";
            costLine = $"{upgradeData.DubloonCost} Dubloons";
        }
        else
        {
            canInteract = false;
            targetColor = tooExpensiveColor;
            statusLine = $"{upgradeData.DubloonCost} Dubloons";
            costLine = $"{upgradeData.DubloonCost} Dubloons";
        }

        if (upgradeButton != null)
            upgradeButton.interactable = canInteract;

        if (stateBackground != null)
            stateBackground.color = targetColor;

        if (costText != null)
            costText.text = costLine;

        if (upgradeText != null)
        {
            upgradeText.gameObject.SetActive(!hasIcon);
            if (!hasIcon)
            {
                upgradeText.text = costText != null
                    ? upgradeData.DisplayName
                    : $"{upgradeData.DisplayName}\n{statusLine}";
            }
        }
    }
}
