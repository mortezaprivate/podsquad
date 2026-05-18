using UnityEngine;

public class PlasticDrift : MonoBehaviour
{
    OceanWavesStylised ocean;
    bool underwater;
    float surfaceOffset;
    float depthBelowSurface;

    public void Init(OceanWavesStylised oceanWaves, bool isUnderwater, float surfaceYOffset, float underwaterDepth)
    {
        ocean = oceanWaves;
        underwater = isUnderwater;
        surfaceOffset = surfaceYOffset;
        depthBelowSurface = underwaterDepth;
    }

    void Update()
    {
        Vector3 position = transform.position;

        if (ocean != null)
        {
            float surfaceY = ocean.transform.position.y + ocean.SampleHeight(position.x, position.z, Time.time * ocean.speed);
            position.y = underwater ? surfaceY - depthBelowSurface : surfaceY + surfaceOffset;
        }

        transform.position = position;
    }
}
