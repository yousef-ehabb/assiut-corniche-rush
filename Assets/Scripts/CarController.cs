using UnityEngine;
using UnityEngine.InputSystem;

// Street-racing arcade car controller for two players on the same keyboard.
// Player 1 (default Assiut Taxi): W A S D + Left Shift for turbo, R to respawn.
// Player 2 (default Nile Microbus): Arrow keys + Right Shift for turbo, Backspace to respawn.
[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("Player & Tuning")]
    public int playerNumber = 1;
    public float acceleration = 28f;
    public float maxSpeed = 25f;
    public float turnSpeed = 110f;
    public float brakeForce = 44f;
    public float turboMultiplier = 1.48f;

    [Header("Grounded Feel (weight & friction)")]
    // Downforce grows with speed so the car is pressed into the road instead of floating.
    public float downforceAtTopSpeed = 26f;
    // Extra gravity while airborne (not during a jump-pad launch) so jumps land quickly.
    public float extraAirGravity = 22f;
    // How hard the tires cancel sideways sliding. Lower only while handbraking (drift).
    public float lateralGrip = 11f;
    public float handbrakeGrip = 2.2f;
    // Engine braking + rolling resistance when the throttle is released.
    public float engineBraking = 7f;
    public float rollingDrag = 0.35f;
    public float reverseTopSpeed = 9f;

    [Header("Nitro Tank")]
    public float nitroDrainRate = 0.42f;
    public float nitroRefillRate = 0.22f;

    [Header("Visuals & Effects")]
    public Transform[] wheels;
    public ParticleSystem nitroFlames;
    public ParticleSystem tireSmoke;
    public ParticleSystem collisionSparks;
    public GameObject shieldVisual;
    public GameObject brakeGlowObject;

    [Header("Audio")]
    public AudioSource engineSound;
    public AudioSource crashSound;

    Rigidbody rb;
    float throttle;
    float steering;
    bool wantsTurbo;
    bool usingTurbo;
    bool handbrake;
    bool grounded;
    float airLaunchTimer;      // grace period after a jump pad so extra gravity does not kill the jump
    float landingSettle;       // visual suspension squash after landing
    float bodyRoll;            // smoothed visual lean, degrees
    float bodyPitch;
    Transform visualModel;     // "VisualModel" child swapped by RaceManager per garage choice
    float slowTimer;
    float boostFxTimer;
    float crashCooldown;
    float sparkCooldown;
    float nitroAmount = 1f;

    public float SpeedKmh { get; private set; }
    public float NitroNormalized => nitroAmount;
    public bool ShieldActive { get; set; }
    public bool CanControl { get; set; } = true;
    public bool IsSlowed => slowTimer > 0f;
    public bool IsTurboActive => usingTurbo || boostFxTimer > 0f;
    public bool IsBraking => throttle < -0.1f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        // Low center of mass keeps vehicles stable during high-speed drifts and ramp landings.
        rb.centerOfMass = new Vector3(0f, -0.55f, 0f);
        // Cap depenetration speed so road seams can never catapult a vehicle into the air.
        rb.maxDepenetrationVelocity = 4.0f;
        // Weight: resist spinning/flipping and bleed a little speed naturally.
        rb.angularDamping = 2.5f;
        rb.linearDamping = 0.12f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void Update()
    {
        ReadInput();
        SpeedKmh = rb.linearVelocity.magnitude * 3.6f;

        if (crashCooldown > 0f) crashCooldown -= Time.deltaTime;
        if (sparkCooldown > 0f) sparkCooldown -= Time.deltaTime;
        if (boostFxTimer > 0f) boostFxTimer -= Time.deltaTime;

        // Drain nitro while boosting with Shift; refill smoothly when cruising.
        bool canBoost = CanControl && Time.timeScale > 0.01f && wantsTurbo && throttle > 0.1f && nitroAmount > 0.02f;
        usingTurbo = canBoost;
        if (usingTurbo)
            nitroAmount = Mathf.Clamp01(nitroAmount - nitroDrainRate * Time.deltaTime);
        else if (Time.timeScale > 0.01f)
            nitroAmount = Mathf.Clamp01(nitroAmount + nitroRefillRate * Time.deltaTime);

        // Spin wheel transforms proportional to forward/reverse speed.
        float forwardSign = Vector3.Dot(rb.linearVelocity, transform.forward) >= 0f ? 1f : -1f;
        if (wheels != null)
        {
            foreach (Transform wheel in wheels)
            {
                if (wheel != null)
                    wheel.Rotate(Vector3.right * (SpeedKmh * forwardSign * Time.deltaTime * 5.5f));
            }
        }

        // Toggle active Shield energy aura.
        if (shieldVisual != null && shieldVisual.activeSelf != ShieldActive)
            shieldVisual.SetActive(ShieldActive);

        // Toggle bright rear brake-light flare while braking/reversing.
        if (brakeGlowObject != null && brakeGlowObject.activeSelf != IsBraking)
            brakeGlowObject.SetActive(IsBraking);

        // Afterburner nitro flames during Shift turbo or Nitro pad burst.
        if (nitroFlames != null)
        {
            if (IsTurboActive && !nitroFlames.isPlaying) nitroFlames.Play();
            else if (!IsTurboActive && nitroFlames.isPlaying) nitroFlames.Stop();
        }

        // Tire smoke when drifting through corners, braking hard, or boosting.
        if (tireSmoke != null)
        {
            bool shouldSmoke = SpeedKmh > 16f && (handbrake || Mathf.Abs(steering) > 0.18f || IsTurboActive || (IsBraking && SpeedKmh > 30f));
            if (shouldSmoke && !tireSmoke.isPlaying) tireSmoke.Play();
            else if (!shouldSmoke && tireSmoke.isPlaying) tireSmoke.Stop();
        }

        // Visual weight transfer: body leans out of corners, dives under braking,
        // squats under acceleration, and settles after landing. Visual only, no physics change.
        if (visualModel == null) visualModel = transform.Find("VisualModel");
        if (visualModel != null)
        {
            float speed01 = Mathf.Clamp01(SpeedKmh / 90f);
            float targetRoll = -steering * 3.2f * speed01;
            float targetPitch = (throttle > 0.1f ? -1.4f : (IsBraking ? 2.2f : 0f)) * speed01;
            bodyRoll = Mathf.Lerp(bodyRoll, targetRoll, Time.deltaTime * 6f);
            bodyPitch = Mathf.Lerp(bodyPitch, targetPitch, Time.deltaTime * 6f);
            landingSettle = Mathf.Max(0f, landingSettle - Time.deltaTime * 3.5f);
            float squash = 1f - 0.06f * landingSettle;
            visualModel.localRotation = Quaternion.Euler(bodyPitch, 0f, bodyRoll);
            visualModel.localScale = new Vector3(1f, squash, 1f);
        }

        // Modulate engine pitch and volume with speed; mute while paused.
        if (engineSound != null)
        {
            engineSound.volume = Time.timeScale > 0.01f ? (IsTurboActive ? 0.30f : 0.22f) : 0f;
            engineSound.pitch = 0.85f + Mathf.Clamp01(SpeedKmh / 130f) * 1.15f;
        }
    }

    void ReadInput()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !CanControl || Time.timeScale <= 0.01f)
        {
            throttle = 0f;
            steering = 0f;
            wantsTurbo = false;
            handbrake = false;
            return;
        }

        if (playerNumber == 1)
        {
            throttle = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
            steering = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
            wantsTurbo = kb.leftShiftKey.isPressed;
            handbrake = kb.spaceKey.isPressed;

            if (kb.rKey.wasPressedThisFrame)
                RaceManager.Instance?.RespawnCarAtLastCheckpoint(this);
        }
        else
        {
            throttle = (kb.upArrowKey.isPressed ? 1f : 0f) - (kb.downArrowKey.isPressed ? 1f : 0f);
            steering = (kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.leftArrowKey.isPressed ? 1f : 0f);
            wantsTurbo = kb.rightShiftKey.isPressed;
            handbrake = kb.rightCtrlKey.isPressed;

            if (kb.backspaceKey.wasPressedThisFrame)
                RaceManager.Instance?.RespawnCarAtLastCheckpoint(this);
        }
    }

    void FixedUpdate()
    {
        if (slowTimer > 0f) slowTimer -= Time.fixedDeltaTime;
        if (airLaunchTimer > 0f) airLaunchTimer -= Time.fixedDeltaTime;
        float slowFactor = slowTimer > 0f ? 0.45f : 1f;

        // Grounded check: short ray under the car. Used for downforce/grip/steering.
        grounded = Physics.Raycast(transform.position + Vector3.up * 0.6f, Vector3.down, 1.15f);

        Vector3 forwardVel = Vector3.Project(rb.linearVelocity, transform.forward);
        float currentSpeed = forwardVel.magnitude * Mathf.Sign(Vector3.Dot(rb.linearVelocity, transform.forward));
        float topSpeed = maxSpeed * (usingTurbo ? turboMultiplier : 1f) * slowFactor;
        float speed01 = Mathf.Clamp01(Mathf.Abs(currentSpeed) / Mathf.Max(1f, maxSpeed));

        // --- Weight: downforce while grounded, extra gravity while airborne ---
        if (grounded)
        {
            // Pressed into the road harder the faster we go: no floating over crests.
            rb.AddForce(Vector3.down * (downforceAtTopSpeed * speed01 * speed01), ForceMode.Acceleration);
        }
        else if (airLaunchTimer <= 0f)
        {
            // Heavier fall so airtime feels like a car, not the moon. Jump pads set airLaunchTimer.
            rb.AddForce(Vector3.down * extraAirGravity, ForceMode.Acceleration);
        }

        // --- Engine / brake / reverse ---
        if (throttle > 0f && currentSpeed < topSpeed)
        {
            // Acceleration tapers near top speed instead of hitting a wall of speed.
            float taper = 1f - 0.55f * Mathf.Clamp01(currentSpeed / Mathf.Max(1f, topSpeed));
            rb.AddForce(transform.forward * (acceleration * taper * (usingTurbo ? turboMultiplier : 1f)), ForceMode.Acceleration);
        }
        else if (throttle < 0f)
        {
            if (currentSpeed > 1f)
                rb.AddForce(-transform.forward * brakeForce, ForceMode.Acceleration);
            else if (currentSpeed > -reverseTopSpeed)
                rb.AddForce(-transform.forward * (acceleration * 0.55f), ForceMode.Acceleration);
        }
        else if (grounded && Mathf.Abs(currentSpeed) > 0.2f)
        {
            // Engine braking: lifting off the throttle slows the car like a real gearbox.
            rb.AddForce(-transform.forward * (Mathf.Sign(currentSpeed) * engineBraking), ForceMode.Acceleration);
        }

        // Rolling resistance + air drag: speed bleeds off gradually, more at high speed.
        if (grounded)
            rb.AddForce(-forwardVel * rollingDrag * (0.4f + speed01), ForceMode.Acceleration);

        // Handbrake: strong rear braking, grip drops so the car can drift.
        if (handbrake && grounded && Mathf.Abs(currentSpeed) > 0.5f)
            rb.AddForce(-forwardVel.normalized * brakeForce * 0.55f, ForceMode.Acceleration);

        // --- Steering: strong at low speed, calmer at high speed, weak in the air ---
        float steerAmount = steering * turnSpeed * Time.fixedDeltaTime;
        steerAmount *= Mathf.Clamp01(Mathf.Abs(currentSpeed) / 6f);
        steerAmount *= Mathf.Lerp(1f, 0.55f, speed01);
        if (!grounded) steerAmount *= 0.25f;
        if (handbrake) steerAmount *= 1.35f;
        if (currentSpeed < -0.5f) steerAmount = -steerAmount;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, steerAmount, 0f));

        // --- Tire grip: cancel sideways sliding (friction). Handbrake loosens it for drift. ---
        if (grounded)
        {
            Vector3 sideways = Vector3.Project(rb.linearVelocity, transform.right);
            float grip = handbrake ? handbrakeGrip : lateralGrip;
            rb.AddForce(-sideways * grip, ForceMode.Acceleration);
        }

        // Upright stabilization keeps cars from flipping upside down after high bridge jumps.
        if (Vector3.Dot(transform.up, Vector3.up) < 0.85f)
        {
            Vector3 uprightTorque = Vector3.Cross(transform.up, Vector3.up) * 14f;
            rb.AddTorque(uprightTorque - rb.angularVelocity * 2f, ForceMode.Acceleration);
        }
    }

    public void ApplyBoost(float power)
    {
        boostFxTimer = 1.35f;
        nitroAmount = Mathf.Clamp01(nitroAmount + 0.55f);
        rb.AddForce(transform.forward * power, ForceMode.VelocityChange);
        RaceManager.Instance?.ShowToast(this, "NITRO BOOST!", ToastStyle.Gold, 1.3f);
    }

    public void ApplyJump(float upwardPower, float forwardPower)
    {
        boostFxTimer = 1.0f;
        airLaunchTimer = 0.9f; // let the jump arc play out before extra gravity pulls us down
        rb.AddForce(Vector3.up * upwardPower + transform.forward * forwardPower, ForceMode.VelocityChange);
        RaceManager.Instance?.ShowToast(this, "AIR LAUNCH!", ToastStyle.Cyan, 1.2f);
    }

    public void ApplySlow(float seconds)
    {
        if (ShieldActive)
        {
            ShieldActive = false;
            RaceManager.Instance?.ShowToast(this, "SHIELD BLOCKED OIL!", ToastStyle.Cyan, 1.6f);
            return;
        }
        slowTimer = seconds;
        RaceManager.Instance?.ShowToast(this, "OIL SLICK!", ToastStyle.Red, 1.8f);
    }

    public void Respawn(Vector3 position, Quaternion rotation)
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        slowTimer = 0f;
        airLaunchTimer = 0f;
        bodyRoll = 0f;
        bodyPitch = 0f;
        transform.SetPositionAndRotation(position + Vector3.up * 0.8f, rotation);
        RaceManager.Instance?.ShowToast(this, "RESPAWNED", ToastStyle.Cyan, 1.0f);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.contactCount == 0) return;
        float impact = collision.relativeVelocity.magnitude;
        Vector3 normal = collision.GetContact(0).normal;
        // Ignore routine flat road/ramp contact so driving over seams never triggers fake sparks or crash audio.
        bool isWallOrCarHit = Mathf.Abs(normal.y) < 0.62f;
        if (isWallOrCarHit && impact > 4.8f)
        {
            // Barrier hits scrub speed instead of bouncing/launching the car.
            rb.linearVelocity *= 0.72f;
            rb.angularVelocity *= 0.6f;
            if (crashSound != null && crashCooldown <= 0f)
            {
                crashSound.Play();
                crashCooldown = 0.25f;
            }
            TriggerSparks(collision, 18);
            ChaseCamera.ShakeForPlayer(playerNumber, Mathf.Clamp(impact * 0.022f, 0.08f, 0.34f), 0.22f);
        }
        else if (!isWallOrCarHit && impact > 11.5f)
        {
            landingSettle = 1f; // visual suspension squash, decays in Update
            // Subtle landing thud camera shake after big Track 2 bridge jumps.
            ChaseCamera.ShakeForPlayer(playerNumber, Mathf.Clamp((impact - 9f) * 0.015f, 0.06f, 0.20f), 0.16f);
        }
    }

    void OnCollisionStay(Collision collision)
    {
        if (SpeedKmh > 35f && sparkCooldown <= 0f && collision.contactCount > 0)
        {
            Vector3 normal = collision.GetContact(0).normal;
            if (Mathf.Abs(normal.y) < 0.45f)
            {
                TriggerSparks(collision, 7);
                sparkCooldown = 0.10f;
            }
        }
    }

    void TriggerSparks(Collision collision, int count)
    {
        if (collisionSparks != null && collision.contactCount > 0)
        {
            collisionSparks.transform.position = collision.GetContact(0).point + Vector3.up * 0.1f;
            collisionSparks.Emit(count);
        }
    }
}
