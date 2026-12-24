using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public enum PowerUpType { Nitro, Shield, OilSlick, JumpPad }

// Interactive Blur-style power-up / hazard tile with distinct 3D icon, floating badge,
// glow light, pickup flash, particle burst, SFX, and visible radial respawn timer ring.
public class PowerUp : MonoBehaviour
{
    public PowerUpType type = PowerUpType.Nitro;
    public float respawnSeconds = 5f;
    public Transform rotatingIcon;
    public GameObject activeVisualRoot;
    public GameObject respawnRingRoot;
    public Image respawnFillImage;
    public Light glowLight;
    public AudioSource pickupSound;
    public ParticleSystem pickupParticles;

    Collider triggerCollider;
    Vector3 iconBaseLocalPos;
    float baseLightIntensity = 6f;
    float bobOffset;
    bool isRespawning;

    void Awake()
    {
        triggerCollider = GetComponent<Collider>();
        if (rotatingIcon != null) iconBaseLocalPos = rotatingIcon.localPosition;
        if (glowLight != null) baseLightIntensity = glowLight.intensity;
        bobOffset = Random.Range(0f, Mathf.PI * 2f);

        if (respawnRingRoot != null) respawnRingRoot.SetActive(false);
    }

    void Update()
    {
        if (isRespawning) return;

        // Spin and gently hover the 3D icon so it catches the eye from far down the road.
        if (rotatingIcon != null)
        {
            rotatingIcon.Rotate(Vector3.up * (95f * Time.deltaTime), Space.World);
            float yBob = Mathf.Sin(Time.time * 3.1f + bobOffset) * 0.18f;
            rotatingIcon.localPosition = iconBaseLocalPos + Vector3.up * yBob;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (isRespawning) return;
        CarController car = other.GetComponentInParent<CarController>();
        if (car == null) return;

        switch (type)
        {
            case PowerUpType.Nitro:
                car.ApplyBoost(12f);
                break;
            case PowerUpType.Shield:
                car.ShieldActive = true;
                RaceManager.Instance?.ShowToast(car, "SHIELD READY!", ToastStyle.Cyan, 1.35f);
                break;
            case PowerUpType.OilSlick:
                car.ApplySlow(2.5f);
                break;
            case PowerUpType.JumpPad:
                car.ApplyJump(10.5f, 6.5f);
                break;
        }

        if (pickupSound != null) pickupSound.Play();
        if (pickupParticles != null) pickupParticles.Play();
        StartCoroutine(HideAndRespawn());
    }

    IEnumerator HideAndRespawn()
    {
        isRespawning = true;
        if (triggerCollider != null) triggerCollider.enabled = false;

        // Brief bright pickup flash before entering cooldown state.
        if (glowLight != null) glowLight.intensity = baseLightIntensity * 3.0f;
        yield return new WaitForSeconds(0.12f);

        if (activeVisualRoot != null) activeVisualRoot.SetActive(false);
        if (glowLight != null) glowLight.intensity = baseLightIntensity * 0.25f;

        // Show circular recharging ring on the road pad until respawn finishes.
        if (respawnRingRoot != null) respawnRingRoot.SetActive(true);
        float elapsed = 0f;
        while (elapsed < respawnSeconds)
        {
            elapsed += Time.deltaTime;
            if (respawnFillImage != null)
                respawnFillImage.fillAmount = Mathf.Clamp01(elapsed / respawnSeconds);
            yield return null;
        }

        if (respawnRingRoot != null) respawnRingRoot.SetActive(false);
        if (activeVisualRoot != null) activeVisualRoot.SetActive(true);
        if (glowLight != null) glowLight.intensity = baseLightIntensity;
        if (triggerCollider != null) triggerCollider.enabled = true;
        isRespawning = false;
    }
}
