using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Plays a skippable 10.4-second Need-for-Speed / Fast-&-Furious style opening cinematic
// in MainMenu on initial game launch, then smoothly hands off to the live Start Menu.
// Any key press, Esc, or mouse click skips straight to the live Start Menu.
public class IntroCinematic : MonoBehaviour
{
    public static bool HasPlayedIntroThisSession = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSessionFlag()
    {
        HasPlayedIntroThisSession = false;
    }

    [Header("Links")]
    public MenuManager menuManager;
    public Camera introCamera;
    public GameObject introOverlayRoot;
    public GameObject introStageRoot;

    [Header("Hero Car & FX")]
    public Transform heroCarTransform;
    public ParticleSystem heroNitroFlames;
    public ParticleSystem heroTireSmoke;
    public ParticleSystem cameraSpeedStreaks;
    public Light[] heroHeadlights;
    public GameObject[] heroFlareQuads;

    [Header("UI Overlay Elements")]
    public Image blackFadeCurtain;
    public RectTransform topLetterboxBar;
    public RectTransform bottomLetterboxBar;
    public RectTransform titleSlamGroup;
    public CanvasGroup titleSlamCanvasGroup;
    public RectTransform lightStreakTransform;
    public Image lightStreakImage;
    public CanvasGroup skipHintGroup;

    [Header("Audio")]
    public AudioSource introMusicAudio;
    public AudioSource engineRevAudio;
    public AudioSource slamSfxAudio;

    [Header("Timeline (Seconds)")]
    public float totalDuration = 10.4f;
    public float letterboxHeight = 116f;

    Vector3 menuRestPos;
    Quaternion menuRestRot;
    float menuRestFov = 46f;

    Vector3 carStartPos = new Vector3(17.5f, 0.12f, -0.35f);
    Vector3 carStopPos = new Vector3(-2.1f, 0.12f, -0.25f);

    float elapsed;
    bool isPlaying;
    bool slamPlayed;
    bool nitroTriggered;
    bool finishedThisFrame;

    public bool IsPlaying => isPlaying;
    public float ElapsedTime => elapsed;

    public void CaptureMenuCameraPose(Vector3 pos, Quaternion rot, float fov)
    {
        menuRestPos = pos;
        menuRestRot = rot;
        menuRestFov = fov;
    }

    public void BeginIntro()
    {
        if (HasPlayedIntroThisSession)
        {
            CompleteImmediately(false);
            return;
        }

        if (introCamera == null) introCamera = Camera.main;
        HasPlayedIntroThisSession = true;
        isPlaying = true;
        elapsed = 0f;
        slamPlayed = false;
        nitroTriggered = false;

        if (introOverlayRoot != null) introOverlayRoot.SetActive(true);
        if (introStageRoot != null) introStageRoot.SetActive(true);

        if (blackFadeCurtain != null)
            blackFadeCurtain.color = new Color(0f, 0f, 0f, 1f);

        SetLetterbox(letterboxHeight);

        if (titleSlamGroup != null)
        {
            titleSlamGroup.gameObject.SetActive(false);
            titleSlamGroup.localScale = Vector3.one * 2.2f;
        }
        if (titleSlamCanvasGroup != null) titleSlamCanvasGroup.alpha = 0f;
        if (lightStreakImage != null) lightStreakImage.color = new Color(1f, 1f, 1f, 0f);
        if (skipHintGroup != null) skipHintGroup.alpha = 0f;

        if (heroCarTransform != null)
        {
            heroCarTransform.gameObject.SetActive(true);
            heroCarTransform.position = carStartPos;
            heroCarTransform.rotation = Quaternion.Euler(0f, -90f, 0f);
        }
        ToggleParticles(heroNitroFlames, false);
        ToggleParticles(heroTireSmoke, false);
        ToggleParticles(cameraSpeedStreaks, true);
        SetHeadlights(false);

        if (introMusicAudio != null) introMusicAudio.Play();
        if (engineRevAudio != null)
        {
            engineRevAudio.volume = 0f;
            engineRevAudio.pitch = 0.85f;
            engineRevAudio.Play();
        }

        // Apply frame 0 camera pose cleanly so the first frame never flashes the menu camera.
        EvaluateCamera(0f);
    }

    void Update()
    {
        if (!isPlaying) return;

        // Any key, Esc, or left/right mouse click skips cleanly after brief 0.15s debounce.
        if (elapsed > 0.15f && CheckSkipInput())
        {
            SkipIntro();
            return;
        }

        elapsed += Time.unscaledDeltaTime;
        float t = elapsed;

        // Keep skip prompt visible after 0.6s until menu fade-in at 9.5s.
        if (skipHintGroup != null)
        {
            float hintA = t < 9.3f ? Mathf.Clamp01((t - 0.5f) / 0.5f) * 0.82f : Mathf.Clamp01((9.7f - t) / 0.4f);
            skipHintGroup.alpha = hintA;
        }

        // Shot 1 (0.0 - 0.85s): Smooth fade-in from black.
        if (blackFadeCurtain != null)
        {
            float blackA = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.85f));
            blackFadeCurtain.color = new Color(0f, 0f, 0f, blackA);
        }

        // Hero car arrives & drifts under Assiut Barrage gantry (2.8s -> 5.9s) with smoke + Nitro burst.
        UpdateHeroCarAndAudio(t);

        // Camera flyover -> low sweep -> orbit -> smooth return to live menu resting pose.
        EvaluateCamera(t);

        // Shot 4 (8.40s -> 10.4s): Bold title slam + light streak + letterbox retract.
        UpdateTitleSlamAndLetterbox(t);

        if (t >= totalDuration)
        {
            FinishIntro(false);
        }
    }

    bool CheckSkipInput()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.anyKey.wasPressedThisFrame) return true;
        Mouse ms = Mouse.current;
        if (ms != null && (ms.leftButton.wasPressedThisFrame || ms.rightButton.wasPressedThisFrame)) return true;
        return false;
    }

    public void SkipIntro()
    {
        if (!isPlaying) return;
        FinishIntro(true);
    }

    void CompleteImmediately(bool skipped)
    {
        isPlaying = false;
        if (introOverlayRoot != null) introOverlayRoot.SetActive(false);
        if (introStageRoot != null) introStageRoot.SetActive(false);
        ToggleParticles(heroNitroFlames, false);
        ToggleParticles(heroTireSmoke, false);
        ToggleParticles(cameraSpeedStreaks, false);
        if (menuManager != null) menuManager.OnIntroCompleted(skipped);
    }

    void FinishIntro(bool skipped)
    {
        isPlaying = false;
        if (introMusicAudio != null) introMusicAudio.Stop();
        if (engineRevAudio != null) engineRevAudio.Stop();

        ToggleParticles(heroNitroFlames, false);
        ToggleParticles(heroTireSmoke, false);
        ToggleParticles(cameraSpeedStreaks, false);

        if (introCamera != null)
        {
            introCamera.transform.position = menuRestPos;
            introCamera.transform.rotation = menuRestRot;
            introCamera.fieldOfView = menuRestFov;
        }

        if (introStageRoot != null) introStageRoot.SetActive(false);
        if (introOverlayRoot != null) introOverlayRoot.SetActive(false);

        if (menuManager != null) menuManager.OnIntroCompleted(skipped);
    }

    void UpdateHeroCarAndAudio(float t)
    {
        if (heroCarTransform == null) return;

        bool carActive = t >= 2.75f && t < 9.55f;
        if (heroCarTransform.gameObject.activeSelf != carActive)
            heroCarTransform.gameObject.SetActive(carActive);

        if (!carActive) return;

        // Roll in from X=17.5 (past the highway sign) -> X=-2.1 with slight aggressive tail drift angle.
        float moveK = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 2.95f) / 2.65f));
        Vector3 pos = Vector3.Lerp(carStartPos, carStopPos, moveK);
        // Subtle suspension bob while decelerating
        float bounce = Mathf.Sin(t * 9f) * 0.015f * (1f - moveK);
        heroCarTransform.position = pos + Vector3.up * bounce;

        // Slight drift yaw straightening cleanly to face -X / camera 3/4!
        float yaw = Mathf.Lerp(-82f, -118f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 4.4f) / 1.4f)));
        heroCarTransform.rotation = Quaternion.Euler(0f, yaw, 0f);

        SetHeadlights(true);

        // Tire smoke during braking drift (3.6s -> 5.7s) & Nitro flame burst (4.2s -> 6.4s).
        bool smoking = t >= 3.55f && t <= 5.65f;
        ToggleParticles(heroTireSmoke, smoking);

        bool nitroBurst = t >= 4.20f && t <= 6.40f;
        ToggleParticles(heroNitroFlames, nitroBurst);
        if (nitroBurst && !nitroTriggered)
        {
            nitroTriggered = true;
            if (slamSfxAudio != null) slamSfxAudio.Play();
        }

        // Dynamic engine rev audio matching roll-in + nitro rev + idle drop.
        if (engineRevAudio != null)
        {
            float vol = t < 8.4f ? 0.26f : Mathf.Lerp(0.26f, 0f, Mathf.Clamp01((t - 8.4f) / 1.0f));
            engineRevAudio.volume = vol;
            if (t < 4.9f)
                engineRevAudio.pitch = Mathf.Lerp(1.05f, 1.55f, Mathf.Clamp01((t - 2.9f) / 2.0f));
            else if (t < 6.4f)
                engineRevAudio.pitch = 1.78f;
            else
                engineRevAudio.pitch = Mathf.Lerp(1.78f, 0.90f, Mathf.Clamp01((t - 6.4f) / 1.5f));
        }
    }

    void EvaluateCamera(float t)
    {
        if (introCamera == null) return;
        Transform cam = introCamera.transform;

        if (t < 3.0f)
        {
            // Shot 1 (0.0 - 3.0s): Low sweeping flyover along the Assiut Corniche toward the Barrage/University gantry sign & palms!
            float k = Mathf.SmoothStep(0f, 1f, t / 3.0f);
            Vector3 pA = new Vector3(-20.0f, 5.2f, 5.8f);
            Vector3 pB = new Vector3(2.8f, 2.35f, -3.6f);
            cam.position = Vector3.Lerp(pA, pB, k);
            Vector3 lookA = new Vector3(11.0f, 4.4f, 0.2f);
            Vector3 lookB = new Vector3(10.0f, 2.6f, 0.0f);
            cam.LookAt(Vector3.Lerp(lookA, lookB, k));
            introCamera.fieldOfView = Mathf.Lerp(54f, 46f, k);
            ToggleParticles(cameraSpeedStreaks, true);
        }
        else if (t < 6.0f)
        {
            // Shot 2 (3.0 - 6.0s): Sweeping 3/4 tracking shot watching Hero JDM Coupe roll under Assiut sign with headlights, smoke & Nitro!
            float k = Mathf.SmoothStep(0f, 1f, (t - 3.0f) / 3.0f);
            Vector3 pA = new Vector3(-5.8f, 1.32f, -4.4f);
            Vector3 pB = new Vector3(3.4f, 1.40f, -4.8f);
            cam.position = Vector3.Lerp(pA, pB, k);
            Vector3 target = heroCarTransform != null ? heroCarTransform.position + Vector3.up * 0.65f : Vector3.zero;
            cam.LookAt(target);
            introCamera.fieldOfView = Mathf.Lerp(46f, 42f, k);
        }
        else if (t < 8.6f)
        {
            // Shot 3 (6.0 - 8.6s): Hero orbit around the car with sunset palm & highway backdrop!
            float k = Mathf.SmoothStep(0f, 1f, (t - 6.0f) / 2.6f);
            float ang = Mathf.Lerp(212f, 146f, k) * Mathf.Deg2Rad;
            float radius = Mathf.Lerp(5.4f, 5.9f, k);
            Vector3 pivot = carStopPos + Vector3.up * 0.68f;
            cam.position = pivot + new Vector3(Mathf.Cos(ang) * radius, Mathf.Lerp(0.55f, 0.95f, k), Mathf.Sin(ang) * radius);
            cam.LookAt(pivot);
            introCamera.fieldOfView = Mathf.Lerp(42f, 44f, k);
            ToggleParticles(cameraSpeedStreaks, t < 7.8f);
        }
        else
        {
            // Shot 4 (8.6 - 10.4s): Smooth glide out to the live Start Menu resting camera pose!
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 8.6f) / 1.75f));
            float startAng = 146f * Mathf.Deg2Rad;
            Vector3 orbitEnd = carStopPos + Vector3.up * 0.68f + new Vector3(Mathf.Cos(startAng) * 5.9f, 0.95f, Mathf.Sin(startAng) * 5.9f);
            Quaternion orbitRot = Quaternion.LookRotation((carStopPos + Vector3.up * 0.68f) - orbitEnd, Vector3.up);

            // Subtle micro-shake right at the Title Slam impact (8.4s -> 8.85s)
            Vector3 shake = Vector3.zero;
            if (t < 8.95f)
            {
                float sf = Mathf.Clamp01(1f - (t - 8.4f) / 0.55f);
                shake = new Vector3(Mathf.Sin(t * 72f), Mathf.Cos(t * 64f), 0f) * (0.14f * sf);
            }

            cam.position = Vector3.Lerp(orbitEnd, menuRestPos, k) + shake;
            cam.rotation = Quaternion.Slerp(orbitRot, menuRestRot, k);
            introCamera.fieldOfView = Mathf.Lerp(44f, menuRestFov, k);
            ToggleParticles(cameraSpeedStreaks, false);
        }
    }

    void UpdateTitleSlamAndLetterbox(float t)
    {
        // Title slam hits at 8.40s -> holds dramatically -> fades smoothly as menu appears at 9.55s!
        if (t >= 8.40f)
        {
            if (!slamPlayed)
            {
                slamPlayed = true;
                if (slamSfxAudio != null) slamSfxAudio.Play();
            }

            if (titleSlamGroup != null)
            {
                if (!titleSlamGroup.gameObject.activeSelf) titleSlamGroup.gameObject.SetActive(true);
                float k = Mathf.Clamp01((t - 8.40f) / 0.22f);
                float easeOut = 1f - Mathf.Pow(1f - k, 3f);
                titleSlamGroup.localScale = Vector3.Lerp(Vector3.one * 2.25f, Vector3.one, easeOut);
            }

            if (titleSlamCanvasGroup != null)
            {
                float alphaIn = Mathf.Clamp01((t - 8.40f) / 0.14f);
                float alphaOut = t > 9.45f ? 1f - Mathf.Clamp01((t - 9.45f) / 0.55f) : 1f;
                titleSlamCanvasGroup.alpha = alphaIn * alphaOut;
            }

            // Neon light streak sweeps horizontally across the title on impact!
            if (lightStreakTransform != null && lightStreakImage != null)
            {
                float sk = Mathf.Clamp01((t - 8.40f) / 0.65f);
                lightStreakTransform.anchoredPosition = new Vector2(Mathf.Lerp(-760f, 820f, sk), 0f);
                float streakAlpha = Mathf.Sin(sk * Mathf.PI) * 0.95f;
                lightStreakImage.color = new Color(1f, 0.96f, 0.85f, streakAlpha);
            }
        }

        // Retract cinema letterbox bars smoothly from 9.2s -> 10.25s as live Start Menu emerges.
        if (t >= 9.20f)
        {
            float rk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 9.20f) / 1.0f));
            SetLetterbox(Mathf.Lerp(letterboxHeight, 0f, rk));
        }
    }

    void SetLetterbox(float height)
    {
        if (topLetterboxBar != null)
            topLetterboxBar.sizeDelta = new Vector2(topLetterboxBar.sizeDelta.x, height);
        if (bottomLetterboxBar != null)
            bottomLetterboxBar.sizeDelta = new Vector2(bottomLetterboxBar.sizeDelta.x, height);
    }

    void SetHeadlights(bool on)
    {
        if (heroHeadlights != null)
        {
            foreach (Light l in heroHeadlights)
                if (l != null && l.enabled != on) l.enabled = on;
        }
        if (heroFlareQuads != null)
        {
            foreach (GameObject q in heroFlareQuads)
                if (q != null && q.activeSelf != on) q.SetActive(on);
        }
    }

    void ToggleParticles(ParticleSystem ps, bool active)
    {
        if (ps == null) return;
        if (active && !ps.isPlaying) ps.Play();
        else if (!active && ps.isPlaying) ps.Stop();
    }
}
