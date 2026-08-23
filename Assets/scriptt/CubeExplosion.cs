using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
[System.Serializable]
public class FragmentData
{
    public Transform fragment;
    public Vector3 initialLocalPos;
    public Quaternion initialLocalRot;
    public Vector3 initialLocalScale;
}
public class CubeExplosion : MonoBehaviour
{
    public float explosionForce = .2f; // 爆炸力度
    public float explosionRadius = 1f; // 爆炸范围
    public float upwardsModifier = 0.5f; // 向上的推力
    public float destroyDelay = 3f; // 几秒后销毁碎块
    private List<FragmentData> fragments = new List<FragmentData>();
    void Awake()
    {
        foreach (Transform child in transform)
        {
            child.gameObject.layer = LayerMask.NameToLayer("Debris");
            fragments.Add(new FragmentData
            {
                fragment = child,
                initialLocalPos = child.localPosition,
                initialLocalRot = child.localRotation,
                initialLocalScale = child.localScale
            });

            Collider col = child.GetComponent<Collider>();
            if (col == null)
                col = child.gameObject.AddComponent<BoxCollider>();

            Rigidbody rb = child.GetComponent<Rigidbody>();
            if (rb == null)
                rb = child.gameObject.AddComponent<Rigidbody>();

            rb.isKinematic = true;
            rb.useGravity = true;
        }
    }

    public void Explode()
    {
        GameObject cube = GameUtils.GetBlockVisualRoot(transform.parent)?.gameObject;
        if (cube == null) return;
        int index = 0;
        foreach (var f in fragments)
        {
            Rigidbody rb = f.fragment.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.useGravity = false;
                Vector3 randomForce = new Vector3(
                    Random.Range(-2f, 2f),
                    Random.Range(-1f, -1f),
                    Random.Range(-2f, 2f)
                );
                rb.AddForce(randomForce, ForceMode.Impulse);
            }
            f.fragment.transform.DOScale(Vector3.one, 1f).SetEase(Ease.InBack)
            .OnComplete(() =>
            {
                index++;
                if (index == fragments.Count)
                {
                    StartCoroutine(RecycleAfterDelay());
                }
            });
        }
    }
    IEnumerator RecycleAfterDelay()
    {
        yield return new WaitForSeconds(.5f);

        ResetFragments();
        GameObject cube = GameUtils.GetBlockVisualRoot(transform.parent)?.gameObject;
        if (cube == null) yield break;
        cube.SetActive(true);
        transform.gameObject.SetActive(false);
        PlayBlockPool.ReturnCube(transform.parent.gameObject);
    }
    void ResetFragments()
    {
        foreach (var f in fragments)
        {
            f.fragment.localPosition = f.initialLocalPos;
            f.fragment.localRotation = f.initialLocalRot;
            f.fragment.localScale = f.initialLocalScale;

            Rigidbody rb = f.fragment.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
            }
        }
    }
}
