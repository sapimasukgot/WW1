using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using WW1GrandStrategy.Core;
using WW1GrandStrategy.Map;
using WW1GrandStrategy.Modding;
using WW1GrandStrategy.Simulation;
using WW1GrandStrategy.UI;

namespace WW1GrandStrategy.EditorTools
{

    public static class WW1SceneBuilder
    {
        [MenuItem("WW1 Strategy/Build Phase 2 Scenes & Asset Bank")]
        public static void BuildAllPhase2()
        {
            EnsureFolder("Assets/Data");
            EnsureFolder("Assets/Scenes");

            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
            }

            WW1AssetImportSettings.ReimportAllArt();
            AssetDatabase.Refresh();

            var assetBank = BuildOrUpdateAssetBank();
            var mapMat = BuildWorldMapMaterial();

            BuildMainMenuScene(assetBank);
            BuildWorldMapScene(assetBank, mapMat);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/WorldMap.unity", true)
            };

            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            AssetDatabase.SaveAssets();
            Debug.Log("[WW1SceneBuilder] Fase 2 selesai dibangun! Tekan Play pada scene MainMenu.");
        }

        private static GameAssetBank BuildOrUpdateAssetBank()
        {
            const string bankPath = "Assets/Data/GameAssetBank.asset";
            var bank = AssetDatabase.LoadAssetAtPath<GameAssetBank>(bankPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<GameAssetBank>();
                AssetDatabase.CreateAsset(bank, bankPath);
            }

            bank.countryballSprites.Clear();
            bank.portraitSprites.Clear();
            bank.uiSprites.Clear();
            bank.audioClips.Clear();

            PopulateSprites(bank.countryballSprites, "Assets/Art/Countryballs");
            PopulateSprites(bank.portraitSprites, "Assets/Art/Portraits");
            PopulateSprites(bank.uiSprites, "Assets/Art/UI");

            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null)
                {
                    bank.audioClips.Add(new NamedAudioEntry
                    {
                        key = Path.GetFileNameWithoutExtension(path),
                        clip = clip
                    });
                }
            }

            EditorUtility.SetDirty(bank);
            return bank;
        }

        private static void PopulateSprites(List<NamedSpriteEntry> list, string folder)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null)
                {
                    list.Add(new NamedSpriteEntry
                    {
                        key = Path.GetFileNameWithoutExtension(path),
                        sprite = sprite
                    });
                }
            }
        }

        private static Material BuildWorldMapMaterial()
        {
            const string matPath = "Assets/Art/Map/WorldMapMaterial.mat";
            var shader = Shader.Find("WW1Strategy/WorldMapOverlay");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (shader != null)
            {
                mat.shader = shader;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildMainMenuScene(GameAssetBank bank)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.backgroundColor = new Color(0.18f, 0.15f, 0.12f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;

            var sysGo = new GameObject("GameSystems");
            sysGo.AddComponent<GameDataLoader>();
            sysGo.AddComponent<GameSessionContext>();
            sysGo.AddComponent<ModManager>();

            var audioGo = new GameObject("AudioManager");
            var am = audioGo.AddComponent<AudioManager>();
            am.AssignAssetBank(bank);

            var canvas = CreateResponsiveCanvas("MainMenuCanvas");
            var menuUi = canvas.gameObject.AddComponent<MainMenuUI>();
            menuUi.AssignReferences(canvas, bank);

            CreateInputSystemEventSystem();

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");
        }

        private static void BuildWorldMapScene(GameAssetBank bank, Material mapMat)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(MapCameraController));
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.2f;
            cam.backgroundColor = new Color(0.16f, 0.21f, 0.23f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;

            var sysGo = new GameObject("GameSystems");
            sysGo.AddComponent<GameDataLoader>();
            sysGo.AddComponent<GameSessionContext>();
            sysGo.AddComponent<ModManager>();
            sysGo.AddComponent<GameClock>();
            sysGo.AddComponent<WorldStateManager>();
            sysGo.AddComponent<LogisticsManager>();
            sysGo.AddComponent<GeneralManager>();
            sysGo.AddComponent<PublicOrderManager>();
            sysGo.AddComponent<ArmyManager>();
            sysGo.AddComponent<StrategicAiManager>();
            sysGo.AddComponent<CampaignSaveManager>();
            sysGo.AddComponent<HistoricalEventManager>();
            sysGo.AddComponent<CampaignObjectiveManager>();

            var mapRoot = new GameObject("WorldMapRoot");
            var mapSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Map/VisualMap.png");
            var lookupTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Map/ProvinceMap.png");

            var mapGo = new GameObject("VisualWorldMap");
            mapGo.transform.SetParent(mapRoot.transform, false);
            var sr = mapGo.AddComponent<SpriteRenderer>();
            sr.sprite = mapSprite;
            if (mapMat != null) sr.sharedMaterial = mapMat;

            var linesRoot = new GameObject("LogisticsLines").transform;
            linesRoot.SetParent(mapRoot.transform, false);
            var markersRoot = new GameObject("CapitalMarkers").transform;
            markersRoot.SetParent(mapRoot.transform, false);
            var unitBadgesRoot = new GameObject("UnitTroopBadges").transform;
            unitBadgesRoot.SetParent(mapRoot.transform, false);
            var targetLinesRoot = new GameObject("TargetingLines").transform;
            targetLinesRoot.SetParent(mapRoot.transform, false);

            var lookup = mapRoot.AddComponent<ProvinceLookup>();
            lookup.AssignAssets(lookupTex, sr);

            var modeRenderer = mapRoot.AddComponent<MapModeRenderer>();
            modeRenderer.AssignRenderer(sr, linesRoot, markersRoot, bank);
            EditorUtility.SetDirty(modeRenderer);

            var unitOverlay = mapRoot.AddComponent<MapUnitOverlay>();
            unitOverlay.Initialize(unitBadgesRoot, targetLinesRoot, bank);
            EditorUtility.SetDirty(unitOverlay);

            var canvas = CreateResponsiveCanvas("WorldMapCanvas");
            var clashUi = canvas.gameObject.AddComponent<TacticalClashUI>();
            clashUi.AssignReferences(canvas, bank);

            var hud = canvas.gameObject.AddComponent<WorldMapHUD>();
            hud.AssignReferences(canvas, bank);

            var featureModals = canvas.gameObject.AddComponent<WorldMapFeatureModals>();
            featureModals.AssignCanvas(canvas);

            var tutorial = canvas.gameObject.AddComponent<InteractiveTutorialController>();
            tutorial.AssignCanvas(canvas);

            var puppetUi = canvas.gameObject.AddComponent<PuppetTreatyModalUI>();
            puppetUi.AssignCanvas(canvas);

            CreateInputSystemEventSystem();

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/WorldMap.unity");
        }

        private static Canvas CreateResponsiveCanvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static void CreateInputSystemEventSystem()
        {
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            esGo.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
