using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum ToastStyle { Gold, Cyan, Red }

[System.Serializable]
public class PlayerHudElements
{
    public Text speedNumberText;
    public Text vehicleNameText;
    public Image nitroFillImage;
    public Text positionText;
    public Text lapText;
    public Text statusPillText;
    public Image[] checkpointPips;
    public Sprite pipEmptySprite;
    public Sprite pipFilledSprite;

    public GameObject toastPanel;
    public Image toastBgImage;
    public Text toastText;
}

// Manages 3-2-1-GO countdown, laps, ordered checkpoints, live rankings, racing toasts,
// split-screen HUD clusters, Pause menu, How to Play, and Winner screen.
public class RaceManager : MonoBehaviour
{
    public static RaceManager Instance { get; private set; }

    [Header("Race Settings")]
    public string trackDisplayName = "NILE CORNICHE DUSK";
    public string nextTrackSceneName = "Track2_NightCorniche";
    public CarController[] cars;
    public VehicleSpec[] vehicleRoster;
    public Checkpoint[] orderedCheckpoints;
    public int totalLaps = 2;
    public int checkpointsPerLap = 4;
    public float fallHeight = -8f;
    public bool playCountdownOnStart = true;

    [Header("Split-Screen Player HUDs")]
    public PlayerHudElements[] playerHuds;
    public Text timerHudText;

    [Header("Countdown & Toasts")]
    public GameObject countdownRoot;
    public Text countdownText;
    public Sprite toastGoldSprite;
    public Sprite toastCyanSprite;
    public Sprite toastRedSprite;

    [Header("Overlays & Menus")]
    public GameObject pausePanel;
    public GameObject howToPlayPanel;
    public GameObject winnerPanel;
    public Text winnerHeadlineText;
    public Text winnerSubText;
    public Text winnerTimeText;

    [Header("Audio")]
    public AudioSource winSound;
    public AudioSource uiClickSound;
    public AudioSource countdownSound;

    class CarProgress
    {
        public int lap = 1;
        public int nextCheckpoint;
        public int totalPassed;
        public Vector3 respawnPosition;
        public Quaternion respawnRotation;
        public bool finished;
        public float toastTimer;
        public Coroutine toastRoutine;
    }

    Dictionary<CarController, CarProgress> progress = new Dictionary<CarController, CarProgress>();
    Dictionary<CarController, string> selectedVehicleNames = new Dictionary<CarController, string>();
    float raceTime;
    bool raceOver;
    bool isPaused;
    bool countdownActive;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;

        if (orderedCheckpoints == null || orderedCheckpoints.Length == 0)
        {
            List<Checkpoint> found = new List<Checkpoint>(FindObjectsByType<Checkpoint>());
            found.Sort((a, b) => a.checkpointIndex.CompareTo(b.checkpointIndex));
            orderedCheckpoints = found.ToArray();
        }

        // Apply each player's selected garage vehicle and tuned stats before racing.
        ApplySelectedVehicles();

        foreach (CarController car in cars)
        {
            if (car == null) continue;
            progress[car] = new CarProgress
            {
                respawnPosition = car.transform.position,
                respawnRotation = car.transform.rotation
            };
        }

        if (pausePanel != null) pausePanel.SetActive(false);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        if (winnerPanel != null) winnerPanel.SetActive(false);
        if (countdownRoot != null) countdownRoot.SetActive(false);

        if (playerHuds != null)
        {
            foreach (var h in playerHuds)
                if (h != null && h.toastPanel != null)
                    h.toastPanel.SetActive(false);
        }
    }

    void ApplySelectedVehicles()
    {
        if (cars == null || vehicleRoster == null || vehicleRoster.Length == 0) return;

        for (int i = 0; i < cars.Length; i++)
        {
            CarController car = cars[i];
            if (car == null) continue;

            int idx = VehicleSelection.ClampIndex(VehicleSelection.GetIndexForPlayer(car.playerNumber), vehicleRoster.Length);
            VehicleSpec spec = vehicleRoster[idx];
            if (spec == null || spec.visualPrefab == null) continue;

            // Remove old visual mesh child while preserving Rigidbody, scripts, cameras, audio, and particles.
            Transform oldVisual = car.transform.Find("VisualModel");
            if (oldVisual != null)
            {
                oldVisual.name = "OldVisual_Removing";
                Destroy(oldVisual.gameObject);
            }

            GameObject newVisual = Instantiate(spec.visualPrefab, car.transform);
            newVisual.name = "VisualModel";
            newVisual.transform.localPosition = Vector3.zero;
            newVisual.transform.localRotation = Quaternion.identity;
            newVisual.transform.localScale = Vector3.one;

            // Update upper chassis BoxCollider (lifted so it never snags road seams) and smooth bottom skid capsule.
            BoxCollider col = car.GetComponent<BoxCollider>();
            if (col != null)
            {
                float bodyH = Mathf.Max(0.75f, spec.colliderSize.y - 0.30f);
                col.size = new Vector3(spec.colliderSize.x * 0.96f, bodyH, spec.colliderSize.z * 0.94f);
                col.center = new Vector3(0f, 0.30f + bodyH * 0.5f, 0f);
            }
            CapsuleCollider belly = car.GetComponent<CapsuleCollider>();
            if (belly == null) belly = car.gameObject.AddComponent<CapsuleCollider>();
            belly.direction = 2; // along local Z (front-to-back rounded skid belly)
            belly.radius = 0.28f;
            belly.height = Mathf.Max(1.8f, spec.colliderSize.z * 0.94f);
            belly.center = new Vector3(0f, 0.28f, 0f);
            if (col != null && col.sharedMaterial != null)
                belly.sharedMaterial = col.sharedMaterial;

            // Connect separated wheel meshes if the selected car prefab includes them.
            List<Transform> wheels = new List<Transform>();
            foreach (Transform t in newVisual.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Wheel_"))
                    wheels.Add(t);
            }
            car.wheels = wheels.ToArray();

            // Reposition lights and rear FX anchors to the selected vehicle's bumpers.
            if (car.nitroFlames != null)
                car.nitroFlames.transform.localPosition = new Vector3(0f, 0.34f, spec.rearBumperZ - 0.14f);
            if (car.tireSmoke != null)
                car.tireSmoke.transform.localPosition = new Vector3(0f, 0.20f, spec.rearBumperZ + 0.55f);
            if (car.brakeGlowObject != null)
                car.brakeGlowObject.transform.localPosition = new Vector3(0f, spec.taillightY, spec.rearBumperZ - 0.04f);

            Transform beamL = car.transform.Find("HeadlightBeamL");
            Transform beamR = car.transform.Find("HeadlightBeamR");
            Transform tailGlow = car.transform.Find("TaillightRunningGlow");
            if (beamL != null) beamL.localPosition = new Vector3(-0.62f, spec.headlightY, spec.frontHeadlightZ + 0.05f);
            if (beamR != null) beamR.localPosition = new Vector3(0.62f, spec.headlightY, spec.frontHeadlightZ + 0.05f);
            if (tailGlow != null) tailGlow.localPosition = new Vector3(0f, spec.taillightY, spec.rearBumperZ - 0.16f);

            // Apply actual driving stat differences chosen in the garage.
            car.maxSpeed = spec.maxSpeed;
            car.acceleration = spec.acceleration;
            car.turnSpeed = spec.turnSpeed;
            car.nitroDrainRate = spec.nitroDrainRate;

            selectedVehicleNames[car] = spec.displayName;
            if (playerHuds != null && i < playerHuds.Length && playerHuds[i] != null && playerHuds[i].vehicleNameText != null)
                playerHuds[i].vehicleNameText.text = "P" + car.playerNumber + "  //  " + spec.displayName;
        }
    }

    void Start()
    {
        if (playCountdownOnStart && countdownRoot != null && countdownText != null)
            StartCoroutine(RunCountdownSequence());
    }

    IEnumerator RunCountdownSequence()
    {
        countdownActive = true;
        foreach (CarController c in cars)
            if (c != null) c.CanControl = false;

        if (countdownSound != null) countdownSound.Play();
        countdownRoot.SetActive(true);

        string[] steps = { "3", "2", "1", "GO!" };
        Color[] colors =
        {
            new Color(1.0f, 0.25f, 0.22f),
            new Color(1.0f, 0.62f, 0.10f),
            new Color(1.0f, 0.86f, 0.12f),
            new Color(0.0f, 0.94f, 1.0f)
        };

        for (int i = 0; i < steps.Length; i++)
        {
            countdownText.text = steps[i];
            countdownText.color = colors[i];
            countdownText.rectTransform.localScale = Vector3.one * 1.45f;

            if (i == steps.Length - 1)
            {
                countdownActive = false;
                foreach (CarController c in cars)
                    if (c != null) c.CanControl = true;
            }

            float dur = i == steps.Length - 1 ? 0.65f : 0.78f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                countdownText.rectTransform.localScale = Vector3.Lerp(Vector3.one * 1.45f, Vector3.one * 0.95f, k);
                yield return null;
            }
        }

        countdownRoot.SetActive(false);
    }

    public void SkipCountdown()
    {
        StopAllCoroutines();
        countdownActive = false;
        if (countdownRoot != null) countdownRoot.SetActive(false);
        foreach (CarController c in cars)
            if (c != null) c.CanControl = true;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (!raceOver && !countdownActive && kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame))
            TogglePause();

        if (!raceOver && !isPaused && !countdownActive)
            raceTime += Time.deltaTime;

        // Auto-respawn fallen vehicles and check Wrong-Way direction warning.
        foreach (CarController car in cars)
        {
            if (car == null) continue;
            if (car.transform.position.y < fallHeight)
                RespawnCarAtLastCheckpoint(car);

            if (!raceOver && !isPaused && !countdownActive && car.SpeedKmh > 12f)
                CheckWrongWay(car);
        }

        UpdateHud();
    }

    void CheckWrongWay(CarController car)
    {
        if (orderedCheckpoints == null || orderedCheckpoints.Length == 0) return;
        CarProgress p = progress[car];
        int idx = Mathf.Clamp(p.nextCheckpoint, 0, orderedCheckpoints.Length - 1);
        Checkpoint cp = orderedCheckpoints[idx];
        if (cp == null) return;

        Vector3 toCp = Vector3.ProjectOnPlane(cp.transform.position - car.transform.position, Vector3.up).normalized;
        float align = Vector3.Dot(Vector3.ProjectOnPlane(car.transform.forward, Vector3.up).normalized, toCp);
        if (align < -0.45f && p.toastTimer <= 0f)
        {
            ShowToast(car, "WRONG WAY!", ToastStyle.Red, 0.55f);
        }
    }

    float ComputeRaceScore(CarController car)
    {
        CarProgress p = progress[car];
        float score = p.totalPassed * 1000f;
        if (orderedCheckpoints != null && orderedCheckpoints.Length > 0)
        {
            int idx = Mathf.Clamp(p.nextCheckpoint, 0, orderedCheckpoints.Length - 1);
            if (orderedCheckpoints[idx] != null)
            {
                float dist = Vector3.Distance(car.transform.position, orderedCheckpoints[idx].transform.position);
                score += Mathf.Clamp(500f - dist, 0f, 500f);
            }
        }
        return score;
    }

    void UpdateHud()
    {
        if (timerHudText != null)
        {
            int mins = Mathf.FloorToInt(raceTime / 60f);
            float secs = raceTime - mins * 60f;
            timerHudText.text = mins.ToString("00") + ":" + secs.ToString("00.0");
        }

        if (cars == null || playerHuds == null) return;

        // Compute live 1ST / 2ND ranking
        int[] ranks = new int[cars.Length];
        for (int i = 0; i < cars.Length; i++)
        {
            int r = 1;
            if (cars[i] != null)
            {
                float si = ComputeRaceScore(cars[i]);
                for (int j = 0; j < cars.Length; j++)
                {
                    if (i != j && cars[j] != null && ComputeRaceScore(cars[j]) > si)
                        r++;
                }
            }
            ranks[i] = r;
        }

        for (int i = 0; i < cars.Length && i < playerHuds.Length; i++)
        {
            CarController car = cars[i];
            PlayerHudElements hud = playerHuds[i];
            if (car == null || hud == null || !progress.ContainsKey(car)) continue;

            CarProgress p = progress[car];
            if (p.toastTimer > 0f) p.toastTimer -= Time.deltaTime;

            if (hud.speedNumberText != null)
                hud.speedNumberText.text = Mathf.RoundToInt(car.SpeedKmh).ToString();

            if (hud.nitroFillImage != null)
                hud.nitroFillImage.fillAmount = car.NitroNormalized;

            if (hud.positionText != null)
            {
                hud.positionText.text = ranks[i] == 1 ? "1ST" : "2ND";
                hud.positionText.color = ranks[i] == 1
                    ? new Color(1.0f, 0.78f, 0.08f)
                    : new Color(0.84f, 0.90f, 0.96f);
            }

            if (hud.lapText != null)
                hud.lapText.text = "LAP " + Mathf.Min(p.lap, totalLaps) + "/" + totalLaps;

            if (hud.checkpointPips != null)
            {
                for (int k = 0; k < hud.checkpointPips.Length; k++)
                {
                    if (hud.checkpointPips[k] == null) continue;
                    hud.checkpointPips[k].sprite = (k < p.nextCheckpoint)
                        ? hud.pipFilledSprite
                        : hud.pipEmptySprite;
                }
            }

            if (hud.statusPillText != null)
            {
                if (car.IsSlowed)
                {
                    hud.statusPillText.text = "OIL SLOW";
                    hud.statusPillText.color = new Color(1.0f, 0.30f, 0.36f);
                }
                else if (car.ShieldActive)
                {
                    hud.statusPillText.text = "SHIELD ON";
                    hud.statusPillText.color = new Color(0.15f, 1.0f, 0.65f);
                }
                else if (car.IsTurboActive)
                {
                    hud.statusPillText.text = "NITRO ACTIVE";
                    hud.statusPillText.color = new Color(1.0f, 0.78f, 0.08f);
                }
                else
                {
                    hud.statusPillText.text = "NITRO";
                    hud.statusPillText.color = new Color(0.75f, 0.80f, 0.88f);
                }
            }
        }
    }

    public void ShowToast(CarController car, string message, ToastStyle style, float duration)
    {
        if (car == null || playerHuds == null) return;
        int idx = car.playerNumber - 1;
        if (idx < 0 || idx >= playerHuds.Length) return;

        PlayerHudElements hud = playerHuds[idx];
        if (hud == null || hud.toastPanel == null || hud.toastText == null) return;

        CarProgress p = progress[car];
        p.toastTimer = duration;
        hud.toastText.text = message;
        if (hud.toastBgImage != null)
        {
            hud.toastBgImage.sprite = style == ToastStyle.Red
                ? toastRedSprite
                : (style == ToastStyle.Cyan ? toastCyanSprite : toastGoldSprite);
        }

        hud.toastText.color = style == ToastStyle.Red
            ? new Color(1.0f, 0.86f, 0.86f)
            : Color.white;

        if (p.toastRoutine != null) StopCoroutine(p.toastRoutine);
        p.toastRoutine = StartCoroutine(HideToastAfter(hud.toastPanel, duration));
    }

    IEnumerator HideToastAfter(GameObject panel, float duration)
    {
        panel.SetActive(true);
        yield return new WaitForSeconds(duration);
        panel.SetActive(false);
    }

    public void RespawnCarAtLastCheckpoint(CarController car)
    {
        if (car == null || !progress.ContainsKey(car)) return;
        CarProgress p = progress[car];
        car.Respawn(p.respawnPosition, p.respawnRotation);
    }

    public void CarPassedCheckpoint(CarController car, Checkpoint checkpoint)
    {
        if (raceOver || car == null || !progress.ContainsKey(car)) return;
        CarProgress p = progress[car];

        // Enforce strict checkpoint order so shortcuts never count.
        if (checkpoint.checkpointIndex != p.nextCheckpoint) return;

        float laneOffset = car.playerNumber == 1 ? -2.4f : 2.4f;
        p.respawnPosition = checkpoint.transform.position + checkpoint.transform.right * laneOffset;
        p.respawnRotation = checkpoint.transform.rotation;
        p.nextCheckpoint++;
        p.totalPassed++;

        if (p.nextCheckpoint >= checkpointsPerLap)
        {
            p.nextCheckpoint = 0;
            p.lap++;
            if (p.lap > totalLaps)
            {
                FinishRace(car);
            }
            else if (p.lap == totalLaps)
            {
                ShowToast(car, "FINAL LAP!", ToastStyle.Gold, 2.2f);
            }
            else
            {
                ShowToast(car, "LAP " + p.lap + "!", ToastStyle.Cyan, 1.6f);
            }
        }
        else
        {
            ShowToast(car, "CHECKPOINT " + p.nextCheckpoint + "/" + checkpointsPerLap,
                car.playerNumber == 1 ? ToastStyle.Gold : ToastStyle.Cyan, 1.15f);
        }
    }

    void FinishRace(CarController winner)
    {
        progress[winner].finished = true;
        raceOver = true;

        foreach (CarController c in cars)
            if (c != null) c.CanControl = false;

        ShowToast(winner, "FINISH!", ToastStyle.Gold, 3.0f);
        if (winSound != null) winSound.Play();

        int mins = Mathf.FloorToInt(raceTime / 60f);
        float secs = raceTime - mins * 60f;
        string formatted = mins.ToString("00") + ":" + secs.ToString("00.00");

        if (winnerPanel != null) winnerPanel.SetActive(true);
        if (winnerHeadlineText != null)
            winnerHeadlineText.text = "PLAYER " + winner.playerNumber + " WINS";
        if (winnerSubText != null)
        {
            string carName = selectedVehicleNames.ContainsKey(winner)
                ? selectedVehicleNames[winner]
                : (winner.playerNumber == 1 ? "ASSIUT TAXI" : "NILE MICROBUS");
            winnerSubText.text = carName + "  //  1ST PLACE  •  ASSIUT CORNICHE";
        }
        if (winnerTimeText != null)
            winnerTimeText.text = "FINISH TIME  " + formatted;
    }

    public void TogglePause()
    {
        if (raceOver || countdownActive) return;
        PlayUiClick();
        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;

        if (pausePanel != null) pausePanel.SetActive(isPaused);
        if (!isPaused && howToPlayPanel != null) howToPlayPanel.SetActive(false);
    }

    public void ResumeRace()
    {
        if (!isPaused) return;
        TogglePause();
    }

    public void ToggleHowToPlay()
    {
        PlayUiClick();
        if (howToPlayPanel != null)
            howToPlayPanel.SetActive(!howToPlayPanel.activeSelf);
    }

    public void RestartRace()
    {
        PlayUiClick();
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void LoadNextTrack()
    {
        PlayUiClick();
        Time.timeScale = 1f;
        if (!string.IsNullOrEmpty(nextTrackSceneName))
            SceneManager.LoadScene(nextTrackSceneName);
    }

    public void LoadMainMenu()
    {
        PlayUiClick();
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    void PlayUiClick()
    {
        if (uiClickSound != null) uiClickSound.Play();
    }
}
