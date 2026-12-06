using UnityEngine;

// gives a small smooth random tilt, used to fake a trembling hand
public class TremorSimulator : MonoBehaviour
{
    public bool tremorEnabled = false;
    public float rotationAmount = 3f;

    // RaySmoother adds this to the controller rotation every frame
    public Quaternion Offset()
    {
        if (!tremorEnabled)
            return Quaternion.identity;

        // perlin noise changes smoothly, so it feels more like a real hand than pure random
        float noiseX = (Mathf.PerlinNoise(Time.time * 10f, 0f) - 0.5f) * rotationAmount;
        float noiseY = (Mathf.PerlinNoise(0f, Time.time * 10f) - 0.5f) * rotationAmount;

        return Quaternion.Euler(noiseX, noiseY, 0f);
    }
}
