using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Controls Main Menu, 3D Car Selection (P1 -> P2), Track Selection, and How to Play.
// All menus use English UI typography with Assiut Corniche Rush branding.
public class MenuManager : MonoBehaviour
{
    public enum MenuScreen { Main, CarSelectP1, CarSelectP2, TrackSelect, HowToPlay }

    [Header("Panels")]
    public GameObject mainPanel;
    public GameObject carSelectPanel;
    public GameObject trackSelectPanel;
    public GameObject howToPlayPanel;

    [Header("3D Scene Staging")]
    public GameObject mainHeroGroup;
    public GameObject carSelectStage;
    public Transform previewPivot;
    public float turntableSpeed = 16f;
    public Vector3 garageCameraOffset = new Vector3(-4.65f, 1.58f, -4.15f);
    public Vector3 garageLookOffset = new Vector3(0f, 0.42f, 0f);
    public float garageFov = 43f;
    public Sprite titleWashGradient;
    public VehicleSpec[] vehicleRoster;
    public GameObject[] previewModels;

    [Header("Car Select UI")]
    public Text carSelectHeaderText;
    public Text carSelectBadgeText;
    public Image carSelectBadgeBg;
    public Image carSelectAccentLine;
    public Text carNameText;
    public Text carCategoryText;
    public Text carCounterText;
    public Text carSelectHintText;
    public Text carSelectOpponentText;
    public Image speedBarFill;
    public Image accelBarFill;
    public Image handlingBarFill;
    public Image confirmButtonBg;
    public Text confirmButtonText;
    public Sprite p1AccentSprite;
    public Sprite p2AccentSprite;

    [Header("Track Select Matchup")]
    public Text matchupSummaryText;

    [Header("Audio")]
    public AudioSource uiClickSound;
    public AudioSource uiConfirmSound;

    [Header("Opening Cinematic")]
    public IntroCinematic introCinematic;

    MenuScreen currentScreen = MenuScreen.Main;
    int browseIndex;
    Transform menuCamera;
    Camera mainCamComp;
    Vector3 menuCameraBasePos;
    Quaternion menuCameraBaseRot;
    float menuCameraBaseFov = 46f;
    float targetSpeedFill;
    float targetAccelFill;
    float targetHandlingFill;
    CanvasGroup mainCanvasGroup;
    Coroutine menuFadeRoutine;

    public MenuScreen CurrentScreen => currentScreen;
    public int BrowseIndex => browseIndex;

    void Start()
    {
        Time.timeScale = 1f;
        if (Camera.main != null)
        {
            mainCamComp = Camera.main;
            menuCamera = mainCamComp.transform;
            menuCameraBasePos = menuCamera.position;
            menuCameraBaseRot = menuCamera.rotation;
            menuCameraBaseFov = mainCamComp.fieldOfView;
        }
        BuildTitleScreenLayout();

        if (mainPanel != null)
        {
            mainCanvasGroup = mainPanel.GetComponent<CanvasGroup>();
            if (mainCanvasGroup == null) mainCanvasGroup = mainPanel.AddComponent<CanvasGroup>();
        }

        if (introCinematic == null) introCinematic = FindAnyObjectByType<IntroCinematic>();
        if (introCinematic != null && !IntroCinematic.HasPlayedIntroThisSession)
        {
            SetActivePanels(false, false, false, false);
            SetStageMode(false);
            introCinematic.CaptureMenuCameraPose(menuCameraBasePos, menuCameraBaseRot, menuCameraBaseFov);
            introCinematic.BeginIntro();
        }
        else
        {
            ShowMainPanel(false);
        }
    }

    public void OnIntroCompleted(bool skipped)
    {
        ShowMainPanel(false);
        if (mainPanel == null || mainCanvasGroup == null) return;
        if (menuFadeRoutine != null) StopCoroutine(menuFadeRoutine);
        menuFadeRoutine = StartCoroutine(FadeInStartMenu(skipped ? 0.18f : 0.60f, skipped ? -20f : -64f));
    }

    System.Collections.IEnumerator FadeInStartMenu(float duration, float startOffsetX)
    {
        RectTransform rt = mainPanel.GetComponent<RectTransform>();
        float t = 0f;
        mainCanvasGroup.alpha = 0f;
        if (rt != null) rt.anchoredPosition = new Vector2(startOffsetX, 0f);
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
            mainCanvasGroup.alpha = k;
            if (rt != null) rt.anchoredPosition = new Vector2(Mathf.Lerp(startOffsetX, 0f, k), 0f);
            yield return null;
        }
        mainCanvasGroup.alpha = 1f;
        if (rt != null) rt.anchoredPosition = Vector2.zero;
    }

    // Title-screen layout: full-screen Corniche backdrop, big logo top-left,
    // menu stack lower-left. No parked hero cars beside a panel.
    void BuildTitleScreenLayout()
    {
        if (mainPanel == null) return;
        Transform card = mainPanel.transform.Find("MainMenuCard");
        if (card == null) return;

        // Dark cinematic wash on the left so type reads over the scene.
        GameObject wash = new GameObject("TitleWash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        wash.transform.SetParent(mainPanel.transform, false);
        wash.transform.SetAsFirstSibling();
        RectTransform washRt = wash.GetComponent<RectTransform>();
        washRt.anchorMin = new Vector2(0f, 0f);
        washRt.anchorMax = new Vector2(0f, 1f);
        washRt.pivot = new Vector2(0f, 0.5f);
        washRt.anchoredPosition = Vector2.zero;
        washRt.sizeDelta = new Vector2(840f, 0f);
        Image washImg = wash.GetComponent<Image>();
        if (titleWashGradient != null)
        {
            washImg.sprite = titleWashGradient;
            washImg.color = Color.white;
        }
        else
        {
            washImg.color = new Color(0.015f, 0.025f, 0.05f, 0.42f);
        }
        washImg.raycastTarget = false;

        // The old card panel disappears; its children move to the full screen.
        Image cardImg = card.GetComponent<Image>();
        if (cardImg != null) { cardImg.color = new Color(0f, 0f, 0f, 0f); cardImg.raycastTarget = false; }

        Place(card, "GameLogo",     new Vector2(0f, 1f), new Vector2(84f, -64f),  new Vector2(760f, 176f), new Vector2(0f, 1f));
        Place(card, "SectionBadge", new Vector2(0f, 1f), new Vector2(92f, -252f), new Vector2(700f, 30f),  new Vector2(0f, 1f));
        Place(card, "PlayRaceBtn",  new Vector2(0f, 0f), new Vector2(92f, 356f),  new Vector2(520f, 76f),  new Vector2(0f, 0.5f));
        Place(card, "HowToPlayBtn", new Vector2(0f, 0f), new Vector2(92f, 262f),  new Vector2(520f, 66f),  new Vector2(0f, 0.5f));
        Place(card, "QuitBtn",      new Vector2(0f, 0f), new Vector2(92f, 178f),  new Vector2(520f, 60f),  new Vector2(0f, 0.5f));
        Place(card, "ControlsHint", new Vector2(0f, 0f), new Vector2(92f, 64f),   new Vector2(860f, 30f),  new Vector2(0f, 0.5f));

        // Left-align the badge and footer hint with the logo/buttons.
        AlignLeft(card, "SectionBadge");
        AlignLeft(card, "ControlsHint");
    }

    void Place(Transform card, string childName, Vector2 anchor, Vector2 pos, Vector2 size, Vector2 pivot)
    {
        Transform child = card.Find(childName);
        if (child == null) return;
        child.SetParent(mainPanel.transform, false);
        RectTransform rt = child.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        // Keep button labels filling their button after resizing.
        Transform label = child.Find("Label");
        if (label != null)
        {
            RectTransform lrt = label.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
        }
    }

    void AlignLeft(Transform card, string childName)
    {
        Transform child = mainPanel.transform.Find(childName);
        if (child == null) child = card.Find(childName);
        Text t = child != null ? child.GetComponent<Text>() : null;
        if (t != null) t.alignment = TextAnchor.MiddleLeft;
    }

    void Update()
    {
        if (introCinematic != null && introCinematic.IsPlaying)
            return;

        // Slowly rotate the active garage vehicle inside the 3D showroom.
        if ((currentScreen == MenuScreen.CarSelectP1 || currentScreen == MenuScreen.CarSelectP2) && previewPivot != null)
            previewPivot.Rotate(0f, turntableSpeed * Time.deltaTime, 0f, Space.World);

        // Smoothly animate stat bars whenever browsing cars.
        if (speedBarFill != null) speedBarFill.fillAmount = Mathf.Lerp(speedBarFill.fillAmount, targetSpeedFill, Time.unscaledDeltaTime * 10f);
        if (accelBarFill != null) accelBarFill.fillAmount = Mathf.Lerp(accelBarFill.fillAmount, targetAccelFill, Time.unscaledDeltaTime * 10f);
        if (handlingBarFill != null) handlingBarFill.fillAmount = Mathf.Lerp(handlingBarFill.fillAmount, targetHandlingFill, Time.unscaledDeltaTime * 10f);

        // Slow cinematic drift across the Corniche behind the title screen;
        // smooth close-up hero framing in the 3D garage.
        if (menuCamera != null && currentScreen == MenuScreen.Main)
        {
            float t = Time.time * 0.07f;
            menuCamera.position = menuCameraBasePos + new Vector3(Mathf.Sin(t) * 1.6f, Mathf.Sin(t * 0.6f) * 0.25f, 0f);
            menuCamera.rotation = menuCameraBaseRot * Quaternion.Euler(0f, Mathf.Sin(t) * 2.2f, 0f);
            if (mainCamComp != null) mainCamComp.fieldOfView = Mathf.Lerp(mainCamComp.fieldOfView, menuCameraBaseFov, Time.unscaledDeltaTime * 7f);
        }
        else if (menuCamera != null && (currentScreen == MenuScreen.CarSelectP1 || currentScreen == MenuScreen.CarSelectP2) && previewPivot != null)
        {
            Vector3 targetPos = previewPivot.position + garageCameraOffset;
            Quaternion targetRot = Quaternion.LookRotation((previewPivot.position + garageLookOffset) - targetPos, Vector3.up);
            float k = Mathf.Clamp01(Time.unscaledDeltaTime * 8f);
            menuCamera.position = Vector3.Lerp(menuCamera.position, targetPos, k);
            menuCamera.rotation = Quaternion.Slerp(menuCamera.rotation, targetRot, k);
            if (mainCamComp != null) mainCamComp.fieldOfView = Mathf.Lerp(mainCamComp.fieldOfView, garageFov, k);
        }
        else if (menuCamera != null)
        {
            menuCamera.position = menuCameraBasePos;
            menuCamera.rotation = menuCameraBaseRot;
            if (mainCamComp != null) mainCamComp.fieldOfView = menuCameraBaseFov;
        }

        HandleKeyboardShortcuts();
    }

    void HandleKeyboardShortcuts()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (currentScreen == MenuScreen.CarSelectP1 || currentScreen == MenuScreen.CarSelectP2)
        {
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
                NextCar();
            else if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
                PrevCar();
            else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                ConfirmCar();
            else if (kb.escapeKey.wasPressedThisFrame)
                BackFromCarSelect();
        }
        else if (currentScreen == MenuScreen.TrackSelect)
        {
            if (kb.escapeKey.wasPressedThisFrame)
                ShowP2CarSelect();
        }
        else if (currentScreen == MenuScreen.HowToPlay)
        {
            if (kb.escapeKey.wasPressedThisFrame)
                ShowMainPanel();
        }
    }

    public void ShowMainPanel() => ShowMainPanel(true);

    void ShowMainPanel(bool withSound)
    {
        if (withSound) PlayClick();
        currentScreen = MenuScreen.Main;
        SetActivePanels(true, false, false, false);
        SetStageMode(false);
    }

    // Main Menu "PLAY" starts the NFS/Blur style P1 -> P2 -> Track Select flow.
    public void StartCarSelectionFlow()
    {
        ShowP1CarSelect();
    }

    public void ShowP1CarSelect()
    {
        PlayClick();
        currentScreen = MenuScreen.CarSelectP1;
        SetActivePanels(false, true, false, false);
        SetStageMode(true);
        browseIndex = VehicleSelection.ClampIndex(VehicleSelection.P1Index, RosterCount());
        RefreshCarSelectUI();
    }

    public void ShowP2CarSelect()
    {
        PlayClick();
        currentScreen = MenuScreen.CarSelectP2;
        SetActivePanels(false, true, false, false);
        SetStageMode(true);
        browseIndex = VehicleSelection.ClampIndex(VehicleSelection.P2Index, RosterCount());
        RefreshCarSelectUI();
    }

    public void ShowTrackSelect()
    {
        PlayClick();
        currentScreen = MenuScreen.TrackSelect;
        SetActivePanels(false, false, true, false);
        SetStageMode(false);
        UpdateMatchupText();
    }

    public void ShowHowToPlay()
    {
        PlayClick();
        currentScreen = MenuScreen.HowToPlay;
        SetActivePanels(false, false, false, true);
        SetStageMode(false);
    }

    public void PrevCar()
    {
        if (RosterCount() == 0) return;
        PlayClick();
        browseIndex = VehicleSelection.ClampIndex(browseIndex - 1, RosterCount());
        RefreshCarSelectUI();
    }

    public void NextCar()
    {
        if (RosterCount() == 0) return;
        PlayClick();
        browseIndex = VehicleSelection.ClampIndex(browseIndex + 1, RosterCount());
        RefreshCarSelectUI();
    }

    public void SelectCarIndex(int idx)
    {
        if (RosterCount() == 0) return;
        browseIndex = VehicleSelection.ClampIndex(idx, RosterCount());
        RefreshCarSelectUI();
    }

    public void ConfirmCar()
    {
        PlayConfirm();
        if (currentScreen == MenuScreen.CarSelectP1)
        {
            VehicleSelection.P1Index = VehicleSelection.ClampIndex(browseIndex, RosterCount());
            ShowP2CarSelect();
        }
        else if (currentScreen == MenuScreen.CarSelectP2)
        {
            VehicleSelection.P2Index = VehicleSelection.ClampIndex(browseIndex, RosterCount());
            ShowTrackSelect();
        }
    }

    public void BackFromCarSelect()
    {
        if (currentScreen == MenuScreen.CarSelectP2) ShowP1CarSelect();
        else ShowMainPanel();
    }

    public void StartTrack1()
    {
        PlayConfirm();
        Time.timeScale = 1f;
        SceneManager.LoadScene("Track1_Corniche");
    }

    public void StartTrack2()
    {
        PlayConfirm();
        Time.timeScale = 1f;
        SceneManager.LoadScene("Track2_NightCorniche");
    }

    public void QuitGame()
    {
        PlayClick();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void SetActivePanels(bool main, bool car, bool track, bool how)
    {
        if (mainPanel != null) mainPanel.SetActive(main);
        if (carSelectPanel != null) carSelectPanel.SetActive(car);
        if (trackSelectPanel != null) trackSelectPanel.SetActive(track);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(how);
    }

    void SetStageMode(bool showroom)
    {
        // Parked hero cars stay hidden: title screen is the Corniche itself.
        if (mainHeroGroup != null) mainHeroGroup.SetActive(false);
        if (carSelectStage != null) carSelectStage.SetActive(showroom);
        if (showroom && previewPivot != null)
            previewPivot.rotation = Quaternion.Euler(0f, 148f, 0f);
    }

    void RefreshCarSelectUI()
    {
        int count = RosterCount();
        bool isP1 = currentScreen == MenuScreen.CarSelectP1;
        Color accent = isP1 ? new Color(1.0f, 0.78f, 0.08f) : new Color(0.0f, 0.90f, 1.0f);

        if (carSelectHeaderText != null)
            carSelectHeaderText.text = isP1 ? "PLAYER 1  //  SELECT YOUR RIDE" : "PLAYER 2  //  SELECT YOUR RIDE";
        if (carSelectBadgeText != null)
        {
            carSelectBadgeText.text = isP1 ? "P1" : "P2";
            carSelectBadgeText.color = new Color(0.04f, 0.05f, 0.08f);
        }
        if (carSelectBadgeBg != null) carSelectBadgeBg.color = accent;
        if (carSelectAccentLine != null) carSelectAccentLine.color = accent;
        if (confirmButtonBg != null)
            confirmButtonBg.sprite = isP1 ? (p1AccentSprite != null ? p1AccentSprite : confirmButtonBg.sprite)
                                          : (p2AccentSprite != null ? p2AccentSprite : confirmButtonBg.sprite);
        if (confirmButtonText != null)
        {
            confirmButtonText.text = isP1 ? "CONFIRM P1  >" : "SELECT TRACK  >";
            confirmButtonText.color = isP1 ? new Color(0.03f, 0.04f, 0.06f) : new Color(0.92f, 0.99f, 1.0f);
        }

        if (carSelectHintText != null)
            carSelectHintText.text = isP1
                ? "A / D  OR  LEFT / RIGHT  BROWSE     •     ENTER  CONFIRM P1     •     ESC  BACK"
                : "A / D  OR  LEFT / RIGHT  BROWSE     •     ENTER  CONFIRM P2     •     ESC  P1 GARAGE";

        if (carSelectOpponentText != null)
        {
            if (isP1)
                carSelectOpponentText.text = "CONTROLS: W A S D + LEFT SHIFT (NITRO)";
            else
                carSelectOpponentText.text = "P1 LOCKED: " + GetVehicleName(VehicleSelection.P1Index) + "   •   P2: ARROWS + RIGHT SHIFT";
        }

        if (previewModels != null)
        {
            for (int i = 0; i < previewModels.Length; i++)
                if (previewModels[i] != null)
                    previewModels[i].SetActive(i == browseIndex);
        }

        if (count > 0 && browseIndex < count && vehicleRoster[browseIndex] != null)
        {
            VehicleSpec spec = vehicleRoster[browseIndex];
            if (carNameText != null) carNameText.text = spec.displayName;
            if (carCategoryText != null)
            {
                carCategoryText.text = spec.category;
                carCategoryText.color = accent;
            }
            if (carCounterText != null) carCounterText.text = (browseIndex + 1).ToString("00") + " / " + count.ToString("00");
            targetSpeedFill = spec.speedRating;
            targetAccelFill = spec.accelRating;
            targetHandlingFill = spec.handlingRating;
        }
    }

    void UpdateMatchupText()
    {
        if (matchupSummaryText == null) return;
        matchupSummaryText.text =
            "P1: " + GetVehicleName(VehicleSelection.P1Index) +
            "     VS     " +
            "P2: " + GetVehicleName(VehicleSelection.P2Index);
    }

    string GetVehicleName(int idx)
    {
        int c = RosterCount();
        if (c == 0) return idx == 0 ? "ASSIUT TAXI" : "NILE MICROBUS";
        var spec = vehicleRoster[VehicleSelection.ClampIndex(idx, c)];
        return spec != null ? spec.displayName : "STREET CAR";
    }

    int RosterCount() => vehicleRoster != null ? vehicleRoster.Length : 0;

    void PlayClick()
    {
        if (uiClickSound != null && Time.timeSinceLevelLoad > 0.05f)
            uiClickSound.Play();
    }

    void PlayConfirm()
    {
        if (uiConfirmSound != null && Time.timeSinceLevelLoad > 0.05f)
            uiConfirmSound.Play();
        else PlayClick();
    }
}
