using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ghost
{
  
    public class BundleSelectController : MonoBehaviour
    {
        [Serializable]
        public class BundleCardRefs
        {
            public Button SelectButton;
            public Image CardBackground;
            public Image TierBar;
            public Image SelectionOutline;
            public TMP_Text TierLabel;
            public TMP_Text ItemCountLabel;
            public TMP_Text[] ItemNames = new TMP_Text[3];
            public TMP_Text[] ItemDescriptions = new TMP_Text[3];
            public TMP_Text AbilityLine;
            public TMP_Text SelectButtonLabel;
        }

        [Header("Cards (0=Easy, 1=Medium, 2=Hard)")]
        public BundleCardRefs[] Cards = new BundleCardRefs[3];

        [Header("Footer Controls")]
        public TMP_Text SelectedSummaryText;
        public Button RerollButton;
        public Button DeployButton;
        public Button BackButton;

        public event Action BackRequested;
        public event Action<Loadout> DeployRequested;

        Loadout[] currentBundles;
        int selectedIndex = 1;
        bool wired;

        void OnEnable()
        {
            WireOnce();
            RollBundles();
        }

        void WireOnce()
        {
            if (wired) return;
            wired = true;

            for (int i = 0; i < Cards.Length; i++)
            {
                int idx = i;
                if (Cards[i]?.SelectButton != null)
                    Cards[i].SelectButton.onClick.AddListener(() => SelectCard(idx));
            }

            if (RerollButton != null)
                RerollButton.gameObject.SetActive(false);

            if (DeployButton != null)
            {
                DeployButton.onClick.AddListener(() =>
                {
                    if (currentBundles == null || selectedIndex < 0 || selectedIndex >= currentBundles.Length)
                        return;
                    DeployRequested?.Invoke(currentBundles[selectedIndex]);
                });
            }

            if (BackButton != null)
                BackButton.onClick.AddListener(() => BackRequested?.Invoke());
        }

        public void RollBundles()
        {
            currentBundles = BundleGenerator.RollThree();
            for (int i = 0; i < Cards.Length && i < currentBundles.Length; i++)
            {
                BindCard(Cards[i], currentBundles[i]);
                if (Cards[i]?.CardBackground != null)
                    StartCoroutine(UIAnimator.PunchScale(Cards[i].CardBackground.rectTransform, 1.03f, 0.18f));
            }

            SelectCard(selectedIndex, silent: true);
        }

        void BindCard(BundleCardRefs card, Loadout loadout)
        {
            if (card == null || loadout == null) return;

            Color tierColor = UITheme.TierColor(loadout.Tier);
            if (card.TierBar != null) card.TierBar.color = tierColor;
            if (card.TierLabel != null)
            {
                card.TierLabel.text = loadout.TierLabel;
                card.TierLabel.color = tierColor;
            }
            if (card.ItemCountLabel != null)
                card.ItemCountLabel.text = loadout.ItemCountLabel;

            BundleItemInfo[] items = loadout.Items ?? Array.Empty<BundleItemInfo>();
            for (int i = 0; i < 3; i++)
            {
                bool hasItem = i < items.Length && items[i] != null;
                if (card.ItemNames[i] != null)
                {
                    card.ItemNames[i].gameObject.SetActive(hasItem);
                    if (hasItem) card.ItemNames[i].text = items[i].DisplayName;
                }
                if (card.ItemDescriptions[i] != null)
                {
                    card.ItemDescriptions[i].gameObject.SetActive(hasItem);
                    if (hasItem) card.ItemDescriptions[i].text = items[i].Description;
                }
            }

            if (card.AbilityLine != null)
                card.AbilityLine.text = $"Ability (1 use): {loadout.AbilityName}";
        }

        public void SelectCard(int index, bool silent = false)
        {
            if (currentBundles == null || index < 0 || index >= currentBundles.Length) return;
            selectedIndex = index;

            for (int i = 0; i < Cards.Length; i++)
            {
                BundleCardRefs card = Cards[i];
                if (card == null) continue;
                bool active = i == selectedIndex;
                Color tierColor = UITheme.TierColor(currentBundles[i].Tier);

                if (card.SelectionOutline != null)
                {
                    card.SelectionOutline.enabled = active;
                    card.SelectionOutline.color = new Color(tierColor.r, tierColor.g, tierColor.b, .14f);
                    card.SelectionOutline.raycastTarget = false;
                }
                if (card.CardBackground != null)
                    card.CardBackground.color = active ? UITheme.BgElevated : UITheme.BgCard;
                if (card.SelectButtonLabel != null)
                {
                    card.SelectButtonLabel.text = active ? "SELECTED" : "SELECT";
                    card.SelectButtonLabel.color = UITheme.TextPrimary;
                }
                if (card.SelectButton != null && card.SelectButton.image != null)
                {
                    card.SelectButton.image.color = active ? UITheme.ButtonTeal : new Color(0.11f, 0.21f, 0.25f, 0.95f);
                }
            }

            Loadout chosen = currentBundles[selectedIndex];
            if (SelectedSummaryText != null)
            {
                SelectedSummaryText.text = $"{chosen.TierLabel}   /   {chosen.AbilityBlurb}   /   Q once per mission";
            }

            if (!silent && Cards[selectedIndex]?.CardBackground != null)
                StartCoroutine(UIAnimator.PunchScale(Cards[selectedIndex].CardBackground.rectTransform, 1.04f, 0.14f));
        }
    }
}
