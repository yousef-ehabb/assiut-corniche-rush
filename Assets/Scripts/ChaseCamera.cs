using System.Collections.Generic;
using UnityEngine;

// Need-for-Speed / Blur style close-up split-screen chase camera.
// Includes smooth follow lag, dynamic turbo FOV kick, speed lines, and impact shake.
public class ChaseCamera : MonoBehaviour
{
    public Transform target;
    public float distance = 4.65f;
    public float height = 1.82f;
    public float lookAhead = 7.5f;
    public float lookHeight = 1.0f;
    public float followSpeed = 11.5f;
    public float baseFov = 58f;
    public float turboFov = 73f;
    public ParticleSystem speedLines;

    static readonly List<ChaseCamera> ActiveCameras = new List<ChaseCamera>();

    Camera cam;
    CarController targetCar;
    float shakeTimer;
    float shakeDuration;
    float shakeIntensity;

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (!ActiveCameras.Contains(this)) ActiveCameras.Add(this);
    }

    void OnDestroy()
    {
        ActiveCameras.Remove(this);
    }

    void Start()
    {
        if (target != null)
        {
            targetCar = target.GetComponent<CarController>();
            transform.position = GetWantedPosition(0f);
            transform.LookAt(target.position + GetFlatForward() * lookAhead + Vector3.up * lookHeight);
        }
    }

    public static void ShakeForPlayer(int playerNumber, float intensity, float duration)
    {
        for (int i = 0; i < ActiveCameras.Count; i++)
        {
            ChaseCamera c = ActiveCameras[i];
            if (c != null && c.targetCar != null && c.targetCar.playerNumber == playerNumber)
                c.AddShake(intensity, duration);
        }
    }

    public void AddShake(float intensity, float duration)
    {
        if (intensity > shakeIntensity || shakeTimer <= 0f)
        {
            shakeIntensity = intensity;
            shakeDuration = Mathf.Max(0.05f, duration);
            shakeTimer = shakeDuration;
        }
    }

    void LateUpdate()
    {
        if (target == null) return;
        if (targetCar == null) targetCar = target.GetComponent<CarController>();

        bool boosting = targetCar != null && targetCar.IsTurboActive;
        float speedRatio = targetCar != null ? Mathf.Clamp01(targetCar.SpeedKmh / 140f) : 0f;

        // Dynamic FOV kick and subtle pullback deliver strong speed sensation on Nitro.
        if (cam != null)
        {
            float wantedFov = boosting ? turboFov : Mathf.Lerp(baseFov, baseFov + 6f, speedRatio);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, wantedFov, 7.0f * Time.deltaTime);
        }

        if (speedLines != null)
        {
            bool showLines = boosting && targetCar.SpeedKmh > 55f;
            if (showLines && !speedLines.isPlaying) speedLines.Play();
            else if (!showLines && speedLines.isPlaying) speedLines.Stop();
        }

        float extraDist = boosting ? 0.65f : 0f;
        Vector3 wanted = GetWantedPosition(extraDist);
        transform.position = Vector3.Lerp(transform.position, wanted, followSpeed * Time.deltaTime);

        Vector3 shakeOffset = Vector3.zero;
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;
            float fade = Mathf.Clamp01(shakeTimer / shakeDuration);
            float sx = (Mathf.PerlinNoise(Time.time * 42f, 0.1f) - 0.5f) * 2f;
            float sy = (Mathf.PerlinNoise(0.2f, Time.time * 42f) - 0.5f) * 2f;
            shakeOffset = (transform.right * sx + transform.up * sy) * (shakeIntensity * fade);
        }

        transform.position += shakeOffset;
        transform.LookAt(target.position + GetFlatForward() * lookAhead + Vector3.up * lookHeight);
    }

    Vector3 GetFlatForward()
    {
        Vector3 flat = Vector3.ProjectOnPlane(target.forward, Vector3.up);
        return flat.sqrMagnitude > 0.001f ? flat.normalized : target.forward;
    }

    Vector3 GetWantedPosition(float extraDist)
    {
        return target.position - GetFlatForward() * (distance + extraDist) + Vector3.up * height;
    }
}
