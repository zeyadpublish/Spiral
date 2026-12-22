// Spiral Nightmares - Main Menu runtime controller.
// Handles Continue / New Game / Chapter Select / Multiplayer / Settings / Quit,
// overlay panels, selection highlight (spiral marker + warm glow) and saving the last played act.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SpiralNightmares
{
    public class SNMainMenuController : MonoBehaviour
    {
        public const string SaveKey = "SN_LastScene";
        public const string VolumeKey = "SN_MasterVolume";
        public const string FirstAct = "SN_Ch1_Act1_SunkenNecropolis";

        [Header("Main menu")]
        public CanvasGroup menuGroup;
        public List<Button> menuButtons = new List<Button>();
        public Button continueButton;
        public Text continueLabel;

        [Header("Selection highlight")]
        public RectTransform selectionMarker;   // spiral icon + glow, moved to the selected item
        public float markerLerp = 18f;

        [Header("Panels")]
        public GameObject chapterPanel;
        public GameObject settingsPanel;
        public GameObject multiplayerPanel;
        public GameObject fadeOverlay;
        public Image fadeImage;

        [Header("Settings widgets")]
        public Slider volumeSlider;
        public Text volumeValue;
        public Text qualityValue;
        public Text fullscreenValue;

        [Header("Chapter select")]
        public List<Button> chapterButtons = new List<Button>();

        GameObject lastSelected;
        bool loading;

        // Record the last played act scene so Continue can resume it (no act scene is modified).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterSaveTracking()
        {
            SceneManager.sceneLoaded -= OnAnySceneLoaded;
            SceneManager.sceneLoaded += OnAnySceneLoaded;
        }

        static void OnAnySceneLoaded(Scene s, LoadSceneMode m)
        {
            if (s.name.StartsWith("SN_Ch") && Application.CanStreamedLevelBeLoaded(s.name))
            {
                PlayerPrefs.SetString(SaveKey, s.name);
                PlayerPrefs.Save();
            }
        }

        public static bool HasSave
        {
            get
            {
                string s = PlayerPrefs.GetString(SaveKey, "");
                return !string.IsNullOrEmpty(s) && s.StartsWith("SN_Ch") && Application.CanStreamedLevelBeLoaded(s);
            }
        }

        void Awake()
        {
            AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
            Time.timeScale = 1f;
        }

        void Start()
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            bool save = HasSave;
            if (continueButton != null) continueButton.interactable = save;
            if (continueLabel != null && !save) continueLabel.color = new Color(0.80f, 0.77f, 0.73f, 0.38f);
            if (volumeSlider != null)
            {
                volumeSlider.SetValueWithoutNotify(AudioListener.volume);
                volumeSlider.onValueChanged.AddListener(SetVolume);
            }
            RefreshSettingsLabels();
            ClosePanels();
            if (fadeOverlay != null) fadeOverlay.SetActive(false);
            Select(save || continueButton == null ? FirstMenuButton() : NextInteractable(continueButton));
        }

        Button FirstMenuButton() { return menuButtons.Count > 0 ? menuButtons[0] : null; }

        Button NextInteractable(Button from)
        {
            int i = menuButtons.IndexOf(from);
            for (int k = 1; k <= menuButtons.Count; k++)
            {
                var b = menuButtons[(i + k) % menuButtons.Count];
                if (b != null && b.interactable) return b;
            }
            return null;
        }

        void Select(Button b)
        {
            if (b == null || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(b.gameObject);
            lastSelected = b.gameObject;
            SnapMarker(b.transform as RectTransform);
        }

        void Update()
        {
            var es = EventSystem.current;
            if (es == null) return;
            var sel = es.currentSelectedGameObject;

            // Mouse hover selects the item under the pointer (like the reference highlight).
            if (sel != null && sel != lastSelected) lastSelected = sel;

            // Never leave the menu without a selection when using keyboard / gamepad.
            if (sel == null && lastSelected != null && lastSelected.activeInHierarchy)
                es.SetSelectedGameObject(lastSelected);

            UpdateMarker();

            if (PanelOpen && CancelPressed()) ClosePanels();
        }

        static bool CancelPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) return true;
            var gp = UnityEngine.InputSystem.Gamepad.current;
            if (gp != null && gp.buttonEast.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape)) return true;
#endif
            return false;
        }

        RectTransform MarkerTarget()
        {
            if (lastSelected == null || menuGroup == null) return null;
            if (!lastSelected.transform.IsChildOf(menuGroup.transform)) return null;
            return lastSelected.transform as RectTransform;
        }

        void SnapMarker(RectTransform t)
        {
            if (selectionMarker == null || t == null) return;
            selectionMarker.anchoredPosition = new Vector2(selectionMarker.anchoredPosition.x, ItemY(t));
        }

        float ItemY(RectTransform t)
        {
            // position of the item's centre in the marker's parent space
            var parent = selectionMarker.parent as RectTransform;
            Vector3 world = t.TransformPoint(t.rect.center);
            return parent.InverseTransformPoint(world).y;
        }

        void UpdateMarker()
        {
            if (selectionMarker == null) return;
            var t = MarkerTarget();
            bool show = t != null && !PanelOpen;
            var cg = selectionMarker.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = Mathf.MoveTowards(cg.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 8f);
            if (!show) return;
            float y = ItemY(t);
            var p = selectionMarker.anchoredPosition;
            p.y = Mathf.Lerp(p.y, y, 1f - Mathf.Exp(-markerLerp * Time.unscaledDeltaTime));
            selectionMarker.anchoredPosition = p;
        }

        bool PanelOpen
        {
            get
            {
                return (chapterPanel != null && chapterPanel.activeSelf) ||
                       (settingsPanel != null && settingsPanel.activeSelf) ||
                       (multiplayerPanel != null && multiplayerPanel.activeSelf);
            }
        }

        // ---------- main menu actions ----------

        public void OnContinue()
        {
            string s = PlayerPrefs.GetString(SaveKey, "");
            LoadAct(HasSave ? s : FirstAct);
        }

        public void OnNewGame()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
            LoadAct(FirstAct);
        }

        public void OnChapterSelect() { OpenPanel(chapterPanel, chapterButtons.Count > 0 ? chapterButtons[0] : null); }

        public void OnMultiplayer() { OpenPanel(multiplayerPanel, FindFirstButton(multiplayerPanel)); }

        public void OnSettings() { OpenPanel(settingsPanel, volumeSlider != null ? volumeSlider : FindFirstButton(settingsPanel)); }

        public void OnBack() { ClosePanels(); }

        public void OnQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void LoadAct(string scene)
        {
            if (loading || string.IsNullOrEmpty(scene)) return;
            if (!Application.CanStreamedLevelBeLoaded(scene)) { Debug.LogWarning("[SNMainMenu] Scene not in build: " + scene); return; }
            loading = true;
            StartCoroutine(LoadRoutine(scene));
        }

        IEnumerator LoadRoutine(string scene)
        {
            if (fadeOverlay != null && fadeImage != null)
            {
                fadeOverlay.SetActive(true);
                float t = 0f;
                while (t < 0.6f)
                {
                    t += Time.unscaledDeltaTime;
                    var c = fadeImage.color; c.a = Mathf.Clamp01(t / 0.6f); fadeImage.color = c;
                    yield return null;
                }
            }
            SceneManager.LoadScene(scene);
        }

        // ---------- panels ----------

        void OpenPanel(GameObject panel, Selectable focus)
        {
            ClosePanels();
            if (panel == null) return;
            panel.SetActive(true);
            if (menuGroup != null) { menuGroup.alpha = 0f; menuGroup.interactable = false; menuGroup.blocksRaycasts = false; }
            if (focus != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(focus.gameObject);
                lastSelected = focus.gameObject;
            }
        }

        public void ClosePanels()
        {
            if (chapterPanel != null) chapterPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (multiplayerPanel != null) multiplayerPanel.SetActive(false);
            if (menuGroup != null) { menuGroup.alpha = 1f; menuGroup.interactable = true; menuGroup.blocksRaycasts = true; }
            if (EventSystem.current != null && menuButtons.Count > 0)
            {
                var b = continueButton != null && continueButton.interactable ? continueButton : NextInteractable(continueButton);
                if (b != null) { EventSystem.current.SetSelectedGameObject(b.gameObject); lastSelected = b.gameObject; }
            }
        }

        static Selectable FindFirstButton(GameObject panel)
        {
            return panel == null ? null : panel.GetComponentInChildren<Selectable>(true);
        }

        // ---------- settings ----------

        public void SetVolume(float v)
        {
            AudioListener.volume = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
            if (volumeValue != null) volumeValue.text = Mathf.RoundToInt(AudioListener.volume * 100f) + "%";
        }

        public void CycleQuality(int dir)
        {
            int n = QualitySettings.names.Length;
            if (n == 0) return;
            int q = (QualitySettings.GetQualityLevel() + dir + n) % n;
            QualitySettings.SetQualityLevel(q, true);
            RefreshSettingsLabels();
        }

        public void QualityDown() { CycleQuality(-1); }
        public void QualityUp() { CycleQuality(1); }

        public void ToggleFullscreen()
        {
            bool full = !Screen.fullScreen;
            Screen.fullScreenMode = full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            Screen.fullScreen = full;
            RefreshSettingsLabels();
        }

        void RefreshSettingsLabels()
        {
            if (volumeValue != null) volumeValue.text = Mathf.RoundToInt(AudioListener.volume * 100f) + "%";
            if (qualityValue != null && QualitySettings.names.Length > 0) qualityValue.text = QualitySettings.names[QualitySettings.GetQualityLevel()];
            if (fullscreenValue != null) fullscreenValue.text = Screen.fullScreen ? "On" : "Off";
        }
    }
}

namespace SpiralNightmares
{
    // Put on every menu item: tells the controller which item is hovered / selected.
    public class SNMenuItem : MonoBehaviour, ISelectHandler, IPointerEnterHandler
    {
        public void OnSelect(BaseEventData e) { }
        public void OnPointerEnter(PointerEventData e)
        {
            var s = GetComponent<Selectable>();
            if (s != null && s.interactable && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }

    // Chapter Select entry: loads one act scene.
    public class SNChapterButton : MonoBehaviour
    {
        public SNMainMenuController menu;
        public string sceneName;
        public void Click() { if (menu != null) menu.LoadAct(sceneName); }
    }
}
