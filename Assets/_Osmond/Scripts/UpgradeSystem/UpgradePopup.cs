using System;
using Alyssa;
using UnityEngine;

public class UpgradePopup : MonoBehaviour
{
    [SerializeField]
    private ResearchTree researchTree;

    [SerializeField]
    private Transform popupActor;

    [SerializeField]
    private Vector3 offset = new Vector3(0f, 0.4f, 0f);

    [SerializeField]
    private bool requireConfirmation = true;

    [SerializeField]
    private float hideAfterSeconds = 6f;

    [SerializeField]
    private float characterSize = 0.008f;

    [SerializeField]
    private TutorialPanel.PanelStyle style = new TutorialPanel.PanelStyle();

    private TutorialPanel currentPanel;

    private void Awake()
    {
        if (researchTree == null)
            researchTree = GetComponent<ResearchTree>();

        if (researchTree == null)
            researchTree = GetComponentInParent<ResearchTree>();
    }

    private void OnEnable()
    {
        if (researchTree != null)
            researchTree.OnUpgradeNodeUnlocked.AddListener(ShowPopup);
    }

    private void OnDisable()
    {
        if (researchTree != null)
            researchTree.OnUpgradeNodeUnlocked.RemoveListener(ShowPopup);

        DismissCurrentPanel();
    }

    private void OnDestroy()
    {
        if (researchTree != null)
            researchTree.OnUpgradeNodeUnlocked.RemoveListener(ShowPopup);

        DismissCurrentPanel();
    }

    private void ShowPopup(SO_Upgrade upgrade)
    {
        if (upgrade == null) return;

        DismissCurrentPanel();

        string title = string.IsNullOrEmpty(upgrade.DisplayName) ? "Upgrade Unlocked" : upgrade.DisplayName;
        string[] pages = BuildPages(upgrade.Description);
        Transform target = popupActor != null ? popupActor : transform;
        float lifetime = requireConfirmation ? 0f : hideAfterSeconds;

        currentPanel = TutorialPanel.Create(
            title,
            pages,
            target,
            offset,
            requireConfirmation,
            lifetime,
            characterSize,
            style,
            OnPanelClosed
        );
    }

    private void OnPanelClosed(bool confirmed)
    {
        currentPanel = null;
    }

    private void DismissCurrentPanel()
    {
        if (currentPanel == null) return;

        currentPanel.Dismiss(true);
        currentPanel = null;
    }

    private static string[] BuildPages(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return new[] { "Upgrade unlocked!" };

        string[] pages = description
            .Replace("\r\n", "\n")
            .Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);

        return pages.Length > 0 ? pages : new[] { description };
    }
}
