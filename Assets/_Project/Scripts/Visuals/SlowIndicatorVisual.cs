using UnityEngine;

public class SlowIndicatorVisual : MonoBehaviour
{
    private ParticleSystem[] particles;
    private float phase;

    private void Awake()
    {
        particles = GetComponentsInChildren<ParticleSystem>(true);
    }

    private void OnEnable()
    {
        phase = 0;
        transform.localRotation = Quaternion.identity;
        foreach (var system in particles)
        {
            system.Clear(false);
            system.Play(false);
        }
    }

    private void Update()
    {
        if (Time.deltaTime <= 0) return;
        phase += Time.deltaTime;
        transform.localRotation = Quaternion.Euler(0, phase * 35, 0);
    }

    private void OnDisable()
    {
        foreach (var system in particles)
            system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
