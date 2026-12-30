#if UNITY_EDITOR
using System.IO;
using MonsterKnight.Upgrades;
using UnityEditor;
using UnityEngine;

namespace MonsterKnight.EditorTools
{
    /// <summary>
    /// Automatically imports the 4 post-wave upgrade PNGs as Sprites (Single, mipmaps off, alpha preserved),
    /// wires them onto Card_MaxHealth / Card_AttackDamage / Card_AttackSpeed / Card_MoveSpeed assets,
    /// and creates/updates Assets/_Project/Resources/UpgradeCardCatalog.asset so Windows builds include them.
    /// </summary>
    [InitializeOnLoad]
    public static class UpgradeCardAssetSetup
    {
        private const string UpgradesFolder = "Assets/_Project/Data/Upgrades";
        private const string ResourcesFolder = "Assets/_Project/Resources";
        private const string CatalogAssetPath = ResourcesFolder + "/UpgradeCardCatalog.asset";
        private const string SessionKey = "MonsterKnight_UpgradeCardSetupRan_v3";

        private struct CardMapping
        {
            public string CardAssetPath;
            public string ImageAssetPath;
            public string Title;
            public string ValueText;
            public string Description;
            public UpgradeStatType StatType;
            public float Amount;
            public MonsterCanColor CanColor;
            public Color Tint;
        }

        private static readonly CardMapping[] Mappings =
        {
            new CardMapping
            {
                CardAssetPath = UpgradesFolder + "/Card_MaxHealth.asset",
                ImageAssetPath = UpgradesFolder + "/health.png",
                Title = "Monster Health",
                ValueText = "+25 Monster Health",
                Description = "Unleash Monster Health! +25 Max HP & instant +25 heal.",
                StatType = UpgradeStatType.MaxHealth,
                Amount = 25f,
                CanColor = MonsterCanColor.Red,
                Tint = new Color(0.902f, 0.1333f, 0.2196f, 1f)
            },
            new CardMapping
            {
                CardAssetPath = UpgradesFolder + "/Card_AttackDamage.asset",
                ImageAssetPath = UpgradesFolder + "/attack power.png",
                Title = "Monster Attack",
                ValueText = "+5 Monster Power",
                Description = "Fuel your blade! +5 raw Monster damage every swing.",
                StatType = UpgradeStatType.AttackDamage,
                Amount = 5f,
                CanColor = MonsterCanColor.Gold,
                Tint = new Color(1f, 0.7216f, 0f, 1f)
            },
            new CardMapping
            {
                CardAssetPath = UpgradesFolder + "/Card_AttackSpeed.asset",
                ImageAssetPath = UpgradesFolder + "/attack speed transparent.png",
                Title = "Monster Attack Speed",
                ValueText = "+0.30 / sec Rush",
                Description = "Pure Monster Energy! +0.30 faster swings per second.",
                StatType = UpgradeStatType.AttackSpeed,
                Amount = 0.3f,
                CanColor = MonsterCanColor.Blue,
                Tint = new Color(0f, 0.7059f, 1f, 1f)
            },
            new CardMapping
            {
                CardAssetPath = UpgradesFolder + "/Card_MoveSpeed.asset",
                ImageAssetPath = UpgradesFolder + "/movement speed.png",
                Title = "Monster Movement",
                ValueText = "+1.0 m/s Surge",
                Description = "Overcharged speed! +1.0 m/s Monster rush across the arena.",
                StatType = UpgradeStatType.MoveSpeed,
                Amount = 1f,
                CanColor = MonsterCanColor.Silver,
                Tint = new Color(0.8627f, 0.8902f, 0.9255f, 1f)
            }
        };

        static UpgradeCardAssetSetup()
        {
            EditorApplication.delayCall += RunAutoSetupOnce;
        }

        private static void RunAutoSetupOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            if (SessionState.GetBool(SessionKey, false))
            {
                return;
            }

            SessionState.SetBool(SessionKey, true);
            SetupUpgradeCards(silentWhenUpToDate: true);
        }

        [MenuItem("MonsterKnight/UI/Setup Upgrade Card Sprites & Catalog", false, 20)]
        public static void SetupUpgradeCardsMenu()
        {
            SetupUpgradeCards(silentWhenUpToDate: false);
        }

        public static void SetupUpgradeCards(bool silentWhenUpToDate)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                return;
            }

            bool anyChanged = false;
            UpgradeCardData[] catalogCards = new UpgradeCardData[Mappings.Length];

            for (int i = 0; i < Mappings.Length; i++)
            {
                CardMapping m = Mappings[i];

                Sprite sprite = EnsureSpriteImport(m.ImageAssetPath, ref anyChanged);
                UpgradeCardData card = AssetDatabase.LoadAssetAtPath<UpgradeCardData>(m.CardAssetPath);
                if (card == null)
                {
                    Debug.LogWarning($"[UpgradeCardAssetSetup] Missing UpgradeCardData at '{m.CardAssetPath}'.");
                    continue;
                }

                bool cardDirty = false;
                if (sprite != null && card.cardIcon != sprite)
                {
                    card.cardIcon = sprite;
                    cardDirty = true;
                }

                if (sprite != null && card.canIcon != sprite)
                {
                    card.canIcon = sprite;
                    cardDirty = true;
                }

                if (card.cardTitle != m.Title)
                {
                    card.cardTitle = m.Title;
                    cardDirty = true;
                }

                if (card.valueDisplayText != m.ValueText)
                {
                    card.valueDisplayText = m.ValueText;
                    cardDirty = true;
                }

                if (card.description != m.Description)
                {
                    card.description = m.Description;
                    cardDirty = true;
                }

                if (card.statType != m.StatType)
                {
                    card.statType = m.StatType;
                    cardDirty = true;
                }

                if (!Mathf.Approximately(card.upgradeAmount, m.Amount))
                {
                    card.upgradeAmount = m.Amount;
                    cardDirty = true;
                }

                if (cardDirty)
                {
                    EditorUtility.SetDirty(card);
                    anyChanged = true;
                }

                catalogCards[i] = card;
            }

            if (!AssetDatabase.IsValidFolder(ResourcesFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Resources");
                anyChanged = true;
            }

            UpgradeCardCatalog catalog = AssetDatabase.LoadAssetAtPath<UpgradeCardCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<UpgradeCardCatalog>();
                catalog.cards = catalogCards;
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
                anyChanged = true;
            }
            else if (NeedsCatalogUpdate(catalog.cards, catalogCards))
            {
                catalog.cards = catalogCards;
                EditorUtility.SetDirty(catalog);
                anyChanged = true;
            }

            if (anyChanged)
            {
                AssetDatabase.SaveAssets();
                Debug.Log("[UpgradeCardAssetSetup] Upgrade card sprites, Card_*.asset icons, and Resources/UpgradeCardCatalog.asset updated!");
            }
            else if (!silentWhenUpToDate)
            {
                Debug.Log("[UpgradeCardAssetSetup] All 4 upgrade card sprites and UpgradeCardCatalog.asset are already up to date.");
            }
        }

        private static Sprite EnsureSpriteImport(string assetPath, ref bool anyChanged)
        {
            if (!File.Exists(assetPath))
            {
                Debug.LogWarning($"[UpgradeCardAssetSetup] Image not found at '{assetPath}'.");
                return null;
            }

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            }

            if (importer != null)
            {
                bool needsReimport = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    needsReimport = true;
                }

                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    needsReimport = true;
                }

                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    needsReimport = true;
                }

                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    needsReimport = true;
                }

                if (importer.maxTextureSize != 1024)
                {
                    importer.maxTextureSize = 1024;
                    needsReimport = true;
                }

                if (needsReimport)
                {
                    importer.SaveAndReimport();
                    anyChanged = true;
                }
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static bool NeedsCatalogUpdate(UpgradeCardData[] existing, UpgradeCardData[] desired)
        {
            if (existing == null || existing.Length != desired.Length)
            {
                return true;
            }

            for (int i = 0; i < desired.Length; i++)
            {
                if (existing[i] != desired[i])
                {
                    return true;
                }
            }

            return false;
        }
    }
}
#endif
