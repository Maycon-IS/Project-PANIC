using System;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PlatformStepDetector : MonoBehaviour
{
    public event Action OnPlayerStepped;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerController>() != null)
            OnPlayerStepped?.Invoke();
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        DetectPlayer(other);
    }

    private void DetectPlayer(Collider2D other)
    {
        if (other.isTrigger)
            return;

        if (other.GetComponentInParent<PlayerController>() != null)
        {
            OnPlayerStepped?.Invoke();
        }
    }

}
