using UnityEngine;

public class BlockController : MonoBehaviour
{
    private CubeExplosion explosion;

    void Awake()
    {
        Transform boomTemp = transform.Find(GameUtils.BlockVisualNodeName);
        if (boomTemp != null)
        {
            explosion = boomTemp.GetComponent<CubeExplosion>();
        }

        GameUtils.ShowBlockVisual(transform);
    }

    public void TriggerExplosion()
    {
        GameUtils.ShowBlockVisual(transform);
        if (explosion != null)
        {
            explosion.Explode();
        }
    }
}
