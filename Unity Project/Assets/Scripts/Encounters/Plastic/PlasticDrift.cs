using UnityEngine;

/* Moves plastic debris with the ocean surface or keeps it below the waves. */
public class PlasticDrift : MonoBehaviour
{
    // Reference to the stylised ocean wave system.
    OceanWavesStylised ocean;

    // Whether this plastic should stay underwater.
    bool underwater;

    // Height offset above the water surface.
    float surfaceOffset;

    // Depth offset below the water surface.
    float depthBelowSurface;

    /* Initializes ocean drift settings for this plastic object. */
    public void Init(OceanWavesStylised oceanWaves, bool isUnderwater, float surfaceYOffset, float underwaterDepth)
    {
        ocean = oceanWaves;
        underwater = isUnderwater;
        surfaceOffset = surfaceYOffset;
        depthBelowSurface = underwaterDepth;
    }

    /* Updates plastic position to follow the ocean surface. */
    void Update()
    {
        Vector3 position = transform.position;

        if (ocean != null)
        {
            // Sample the ocean height at this object's position.
            float surfaceY = ocean.transform.position.y + ocean.SampleHeight(position.x, position.z, Time.time * ocean.speed);

            // Place the plastic above or below the water surface.
            position.y = underwater ? surfaceY - depthBelowSurface : surfaceY + surfaceOffset;
        }

        transform.position = position;
    }
}