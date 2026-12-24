using UnityEngine;

// Metadata and tuned driving stats for each playable garage vehicle.
// Stored as Inspector-editable entries on MenuManager and RaceManager.
[System.Serializable]
public class VehicleSpec
{
    public string displayName = "ASSIUT TAXI";
    public string category = "EGYPTIAN STREET SEDAN";
    public GameObject visualPrefab;

    [Header("Physics & FX Fit")]
    public Vector3 colliderSize = new Vector3(1.9f, 1.35f, 4.45f);
    public Vector3 colliderCenter = new Vector3(0f, 0.72f, 0f);
    public float rearBumperZ = -2.22f;
    public float frontHeadlightZ = 2.18f;
    public float headlightY = 0.74f;
    public float taillightY = 0.80f;

    [Header("Showroom Stat Bars (0 to 1)")]
    [Range(0f, 1f)] public float speedRating = 0.65f;
    [Range(0f, 1f)] public float accelRating = 0.68f;
    [Range(0f, 1f)] public float handlingRating = 0.72f;

    [Header("Actual Race Tuning")]
    public float maxSpeed = 25f;
    public float acceleration = 28f;
    public float turnSpeed = 110f;
    public float nitroDrainRate = 0.42f;
}

// Persists each player's chosen garage vehicle index across scene loads.
public static class VehicleSelection
{
    // Defaults: P1 = Assiut Taxi (0), P2 = Nile Microbus (1).
    public static int P1Index = 0;
    public static int P2Index = 1;

    public static int GetIndexForPlayer(int playerNumber)
    {
        return playerNumber == 1 ? P1Index : P2Index;
    }

    public static void SetIndexForPlayer(int playerNumber, int index, int rosterCount)
    {
        int clamped = ClampIndex(index, rosterCount);
        if (playerNumber == 1) P1Index = clamped;
        else P2Index = clamped;
    }

    public static int ClampIndex(int index, int rosterCount)
    {
        if (rosterCount <= 0) return 0;
        int mod = index % rosterCount;
        return mod < 0 ? mod + rosterCount : mod;
    }
}
