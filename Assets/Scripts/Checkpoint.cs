using UnityEngine;

// Place these around the track in order. The last one is the finish line.
public class Checkpoint : MonoBehaviour
{
    public int checkpointIndex;
    public bool isFinishLine;

    void OnTriggerEnter(Collider other)
    {
        CarController car = other.GetComponentInParent<CarController>();
        if (car == null) return;
        RaceManager.Instance?.CarPassedCheckpoint(car, this);
    }
}
