using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SubzoneEntrance : MonoBehaviour
{
    public string subzone;
    public Vector3 positionOverride;
    public bool usePositionOverride;

    public Vector3 subzoneLevelStartPositionOverride;
    public bool usesubzoneLevelStartPositionOverride;
    public OverworldSubzoneContainer.PlayerDirection subzoneLevelStartDirectionOverride = OverworldSubzoneContainer.PlayerDirection.Left;

    [SerializeField] private Fader fader;
    [SerializeField] private OverworldZoomTransition zoomTransition;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("OverworldHero"))
        {
            // stop hero movement and animation
            TopDownMovement heroMovement = collision.GetComponent<TopDownMovement>();
            heroMovement.StopMovement();
            heroMovement.StopAnimation();

            Vector3 encounterPosition = usePositionOverride ?
                positionOverride : gameObject.transform.position;
            OverworldSubzoneContainer.AddEncounter(
                (Vector2)encounterPosition + Vector2.down, // Offset player from last encounter so we don't auto-collide again.
                subzone,
                OverworldSubzoneContainer.PlayerDirection.Down
            );

            if (usesubzoneLevelStartPositionOverride)
            {
                OverworldSubzoneContainer.AddSubzoneStartPosition(
                    subzoneLevelStartPositionOverride,
                    subzoneLevelStartDirectionOverride
                );
            }

            StartCoroutine(DoSceneExit());
        }
    }

    // Fade to black and zoom in run in parallel, then load the next scene.
    private IEnumerator DoSceneExit()
    {
        if (zoomTransition == null)
        {
            zoomTransition = FindAnyObjectByType<OverworldZoomTransition>();
        }

        if (zoomTransition != null)
        {
            StartCoroutine(zoomTransition.ZoomIn());
        }

        yield return StartCoroutine(fader.DoSteppedFadeIn());

        SceneManager.LoadScene(subzone);

        yield return null;
    }
}
