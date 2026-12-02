using UnityEngine;

public class OverworldInitialization : MonoBehaviour
{
    private void Awake()
    {
        OverworldDestroy();
    }

    private void OverworldDestroy()
    {
        foreach (string tag in PlayerStats.OverworldDestroyList)
        {
            foreach (GameObject obj in GameObject.FindGameObjectsWithTag(tag))
            {
                Destroy(obj);
            }
        }
    }
}
