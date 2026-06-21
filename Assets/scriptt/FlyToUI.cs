using UnityEngine;

public class FlyToUI : MonoBehaviour
{
    private Transform flyingCube;
    private Vector3 startPos;
    private Vector3 targetPos;
    private Vector3 startScale;
    private Vector3 endScale = Vector3.zero;
    private float duration = 1f;
    private float elapsed = 0f;
    private bool isFlying = false;
    public SkillManager selector;
    private int skillType=0;
    private GameObject Sillcube;

    public void Fly(GameObject cube, Cube attr)
    {
        Sillcube = cube;
        skillType = attr.skillType;
        if(skillType==100){
            reback();
            return;
        }
        GameUtils.ShowBlockVisual(cube.transform);
        foreach (Renderer renderer in GameUtils.GetBlockVisualRenderers(cube.transform))
        {
            renderer.material = new Material(renderer.material);
            renderer.material.color = Color.white;
        }
        
        GameObject original = GameObject.FindWithTag("ji" + attr.skillType);
        if (original == null)
        {
            Debug.LogError("找不到标签为 ji" + attr.skillType + " 的对象！");
            return;
        }

        RectTransform rect = original.GetComponent<RectTransform>();
        if (rect == null)
        {
            Debug.LogError("目标对象没有 RectTransform 组件！");
            return;
        }

        Camera uiCamera = Camera.main;
        Vector3 screenPos = RectTransformUtility.WorldToScreenPoint(null, rect.position);
        float z = uiCamera.WorldToScreenPoint(cube.transform.position).z;
        Vector3 worldTarget = uiCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, z));

        // 初始化飞行动画数据
        flyingCube = cube.transform;
        startPos = flyingCube.position;
        startScale = flyingCube.localScale;
        targetPos = worldTarget;
        elapsed = 0f;
        isFlying = true;
    }
    void reback(){
        CubeEvelManager.Instance.ReturnCube(Sillcube);
    }
    private void Update()
    {
        if (!isFlying || flyingCube == null) return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);

        flyingCube.position = Vector3.Lerp(startPos, targetPos, t);
        flyingCube.localScale = Vector3.Lerp(startScale, endScale, t);

        if (t >= 1f)
        {
            isFlying = false;
            selector.updateSkillCount(skillType);
            CubeEvelManager.Instance.ReturnCube(Sillcube);
            // 飞行结束后的处理，比如销毁或回收
            // Destroy(flyingCube.gameObject);
            // 或者调用对象池归还逻辑
        }
    }
}
