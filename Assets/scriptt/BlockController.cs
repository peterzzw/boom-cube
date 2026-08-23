using UnityEngine;

public class BlockController : MonoBehaviour
{
    private CubeExplosion explosion;

    void Awake()
    {
        Transform visual = GameUtils.GetBlockVisualRoot(transform);
        if (visual != null)
            explosion = visual.GetComponent<CubeExplosion>();

        if (explosion == null)
        {
            Transform boom = GameUtils.GetBoomVisualRoot(transform);
            if (boom != null)
                explosion = boom.GetComponent<CubeExplosion>();
        }

        if (explosion == null)
        {
            for (int i = 0; i < 3; i++)
            {
                string name = i == 0 ? GameUtils.Chapter1Level3BlockVisualNodeName
                    : i == 1 ? GameUtils.Chapter1BlockVisualNodeName
                    : GameUtils.Chapter2BlockVisualNodeName;
                Transform t = transform.Find(name);
                if (t == null) continue;
                explosion = t.GetComponent<CubeExplosion>();
                if (explosion != null)
                    break;
            }
        }

        GameUtils.ShowBlockVisual(transform);
    }

    public void TriggerExplosion()
    {
        GameUtils.ShowBlockVisual(transform);
        if (explosion != null)
            explosion.Explode();
    }
}
