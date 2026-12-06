using UnityEngine;

public class TileBehaviorCheck : MonoBehaviour
{
    private static readonly int InForestHash = Animator.StringToHash("inForest");

    public TileMapManager tileMapManager;

    private Animator animator;
    private bool lastInForest;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    private void Update()
    {
        if (tileMapManager == null || animator == null)
        {
            return;
        }

        bool inForest = tileMapManager.GetBehavoirForCurrentTile(transform.position).InForest;
        if (inForest == lastInForest)
        {
            return;
        }

        lastInForest = inForest;
        animator.SetBool(InForestHash, inForest);
    }
}
