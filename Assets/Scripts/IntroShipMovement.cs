using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class IntroShipMovement : MonoBehaviour
{
    [SerializeField] private float floatHeight = 1f;
    [SerializeField] private float floatSpeed = 1f;
    public float speed;

    Quaternion startRot = Quaternion.Euler(0, 0, -4.0f);
    Quaternion endRot = Quaternion.Euler(0, 0, 4.0f);

    private Vector3 startPosition;
    private float waveTimeOffset;
    private float frozenWaveTime;
    private bool bobTiltPaused;

    void Start()
    {
        startPosition = transform.position;
    }

    void Update()
    {
        if (bobTiltPaused)
        {
            // Hold the latched Y and tilt. Horizontal travel can still continue.
            transform.position = new Vector3(
                transform.position.x + (Time.deltaTime * speed),
                transform.position.y,
                transform.position.z
            );
            return;
        }

        float waveTime = Time.time - waveTimeOffset;
        float rawHeightValue = Mathf.Sin(waveTime * floatSpeed) * floatHeight; // this produces a range of values from -floatHeight to floatHeight
        float rotationWave = Mathf.Sin(waveTime * floatSpeed + 1.8f); // phase-shifted sine in the -1 to 1 range, so rotation is delayed from the ship's y position

        float newY = startPosition.y + rawHeightValue; // this is setting the value for the y position of the ship

        // Map the -1 to 1 sine into the 0 to 1 range used by Lerp so tilt reaches the full startRot/endRot range.
        // Objects with no bob stay level.
        float scaledRotationValue = floatHeight == 0f ? 0.5f : (rotationWave + 1f) * 0.5f;
        transform.rotation = Quaternion.Lerp(startRot, endRot, scaledRotationValue); // this is setting the rotation of the ship

        transform.position = new Vector3(transform.position.x + (Time.deltaTime * speed), newY, transform.position.z); // finally, this line sets the ship's position and moves it to the right
    }

    public void PauseBobAndTilt()
    {
        if (bobTiltPaused) return;

        frozenWaveTime = Time.time - waveTimeOffset;
        bobTiltPaused = true;
    }

    public void ResumeBobAndTilt()
    {
        if (!bobTiltPaused) return;

        // Continue the wave from the frozen phase so the ship does not jump on resume.
        waveTimeOffset = Time.time - frozenWaveTime;
        bobTiltPaused = false;
    }

    public IEnumerator SlowDownShip(float duration)
    {
        float elapsedTime = 0;
        float originalSpeedValue = speed;
        while (speed > 0)
        {
            float newSpeed = Mathf.Lerp(originalSpeedValue, 0.0f, elapsedTime / duration);
            speed = newSpeed;
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        yield return null;
    }
}
