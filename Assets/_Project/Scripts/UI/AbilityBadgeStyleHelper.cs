using MonsterKnight.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Shared styling helper for rendering high-contrast colored ability tags
    /// (BURN / SLOW / LEECH / BREAK) on Draft and Shop cards per STYLE_BIBLE Section 5.
    /// </summary>
    public static class AbilityBadgeStyleHelper
    {
        private static readonly Color MonsterDarkText = new Color(0.051f, 0.059f, 0.055f, 1f);
        private static readonly Color CrispLightText = new Color(0.9725f, 0.9804f, 0.9882f, 1f);
        private static readonly Color PlaceholderTextColor = new Color(0.914f, 0.835f, 1f, 1f);

        /// <summary>
        /// Updates the ability badge pill, badge label contrast, accent bar, and value text tint.
        /// </summary>
        public static void Apply(
            SpecialAbilitySpec abilitySpec,
            bool isReservedPlaceholder,
            string placeholderLabel,
            Color baseCanTint,
            Text badgeText,
            ref Image badgeBackground,
            Text valueText,
            Image canAccentBar)
        {
            if (abilitySpec != null)
            {
                Color accent = abilitySpec.accentColor;
                string tag = string.IsNullOrWhiteSpace(abilitySpec.shortBadge)
                    ? abilitySpec.abilityType.ToString().ToUpperInvariant()
                    : abilitySpec.shortBadge.Trim().ToUpperInvariant();

                if (valueText != null)
                {
                    valueText.color = Color.Lerp(accent, CrispLightText, 0.12f);
                }

                if (canAccentBar != null)
                {
                    canAccentBar.color = accent;
                }

                if (badgeText != null)
                {
                    badgeBackground = EnsurePillBackground(badgeText, badgeBackground);
                    if (badgeBackground != null)
                    {
                        badgeBackground.gameObject.SetActive(true);
                        badgeBackground.color = new Color(accent.r, accent.g, accent.b, 0.95f);

                        Outline pillOutline = badgeBackground.GetComponent<Outline>();
                        if (pillOutline != null)
                        {
                            pillOutline.effectColor = new Color(accent.r, accent.g, accent.b, 0.45f);
                        }
                    }

                    bool useDarkLabel = RelativeLuminance(accent) >= 0.42f;
                    badgeText.gameObject.SetActive(true);
                    badgeText.text = tag;
                    badgeText.color = useDarkLabel ? MonsterDarkText : CrispLightText;

                    Shadow labelShadow = badgeText.GetComponent<Shadow>();
                    if (labelShadow != null)
                    {
                        labelShadow.enabled = !useDarkLabel;
                    }
                }

                return;
            }

            if (valueText != null)
            {
                valueText.color = baseCanTint;
            }

            if (canAccentBar != null)
            {
                canAccentBar.color = baseCanTint;
            }

            if (badgeBackground != null)
            {
                badgeBackground.gameObject.SetActive(false);
            }

            if (badgeText != null)
            {
                badgeText.gameObject.SetActive(isReservedPlaceholder);
                if (isReservedPlaceholder)
                {
                    badgeText.text = placeholderLabel;
                    badgeText.color = PlaceholderTextColor;
                }
            }
        }

        private static Image EnsurePillBackground(Text badgeText, Image existingBackground)
        {
            if (existingBackground != null)
            {
                SyncPillRect(badgeText, existingBackground.rectTransform);
                return existingBackground;
            }

            Transform parent = badgeText.transform.parent;
            if (parent == null)
            {
                return null;
            }

            Transform existingChild = parent.Find("AbilityBadgeBg");
            GameObject bgGo = existingChild != null ? existingChild.gameObject : new GameObject("AbilityBadgeBg");
            if (existingChild == null)
            {
                bgGo.layer = badgeText.gameObject.layer;
                bgGo.transform.SetParent(parent, false);
                bgGo.AddComponent<RectTransform>();
            }

            int badgeIndex = badgeText.transform.GetSiblingIndex();
            bgGo.transform.SetSiblingIndex(badgeIndex);

            Image img = bgGo.GetComponent<Image>() ?? bgGo.AddComponent<Image>();
            img.raycastTarget = false;

            Outline outline = bgGo.GetComponent<Outline>() ?? bgGo.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            SyncPillRect(badgeText, img.rectTransform);
            return img;
        }

        private static void SyncPillRect(Text badgeText, RectTransform bgRect)
        {
            RectTransform textRect = badgeText.rectTransform;
            if (textRect == null || bgRect == null)
            {
                return;
            }

            bgRect.anchorMin = new Vector2(0.5f, textRect.anchorMin.y);
            bgRect.anchorMax = new Vector2(0.5f, textRect.anchorMax.y);
            bgRect.pivot = new Vector2(0.5f, textRect.pivot.y);
            bgRect.anchoredPosition = new Vector2(textRect.anchoredPosition.x, textRect.anchoredPosition.y);

            float height = Mathf.Clamp(textRect.sizeDelta.y + 2f, 20f, 28f);
            bgRect.sizeDelta = new Vector2(114f, height);
        }

        private static float RelativeLuminance(Color c)
        {
            return 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        }
    }
}
