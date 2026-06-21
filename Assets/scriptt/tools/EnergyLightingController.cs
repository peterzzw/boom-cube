using UnityEngine;

public class EnergyLightingController : MonoBehaviour
{
    public static EnergyLightingController Instance;

    [Header("绑定灯光（Directional Light）")]
    public Light sun;
    public GridLineRenderer gridRenderer;
    public PlayerController playerController;

    [Header("能量系统 (0~30)")]
    public int maxEnergy = 30;
    public float smoothSpeed = 1f;   // smoothEnergy 的平滑度
    private int tempCode = 1;
    private int tempCodeis = 1;
    public int energy = 0;           // 可瞬间跳变
    private float smoothEnergy = 0f; // 用于表现的平滑值

    [Header("灯光强度")]
    public float minIntensity = 0.3f;
    public float maxIntensity = 2.5f;

    [Header("灯光颜色变化")]
    public Color darkColor = new Color(0.15f, 0.15f, 0.25f);
    public Color brightColor = Color.white;

    [Header("速度控制")]
    public float minSpeed = 0.8f;
    public float maxSpeed = 2.5f;

    private void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        energy = 0;
        smoothEnergy = 0;
    }

    void Update()
    {
        // ---- 1) 平滑能量 ----
        smoothEnergy = Mathf.Lerp(smoothEnergy, energy, Time.deltaTime * smoothSpeed);

        // 归一化 0~1
        float t = smoothEnergy / maxEnergy;

        // ---- 2) 灯光强度 ----
        sun.intensity = Mathf.Lerp(minIntensity, maxIntensity, t);

        // ---- 3) 灯光颜色 ----
        sun.color = Color.Lerp(darkColor, brightColor, t);

        // ---- 4) 格子透明度（反比）----
        // 能量越高，格子越淡；能量越低，格子越显眼
        float alpha;
        if (t <= 0.5f)
        {
            // 0 ~ 0.5 映射到 0~1
            float nt = t / 0.5f;      // 映射到 0~1
            
            // 透明度从 1 → 0
            alpha = Mathf.Lerp(.6f, 0f, nt);
        }
        else
        {
            // 0.5 之后透明度保持 0
            alpha = 0f;
        }
        if (gridRenderer!=null)
        {
            gridRenderer.SetAlpha(alpha);
        }
        

        // if (t <= 0.3f)
        // {
        //     tempCode=1;
            
        //     if (tempCode!=tempCodeis)
        //     {
        //         GameUtils.chengeColor3(playerController.blocks,1);
        //     }
        //     foreach(GameObject tsCube in playerController.tsCubes){
        //         Transform cubeTransform = tsCube.transform.Find("Cube");  
        //         Renderer renderer = cubeTransform.GetComponent<Renderer>();
        //         // renderer.material.color = new Color(.8f, .8f,.8f);
        //         renderer.material.SetColor("_EmissionColor", new Color(.8f, .8f,.8f));
        //         renderer.material.EnableKeyword("_EMISSION");
        //     } 
        //     tempCodeis=1;
        // }
        // else
        // {
        //     tempCode=2;
        //     if (tempCode!=tempCodeis)
        //     {
        //         GameUtils.chengeColor3(playerController.blocks,2);
        //     }
            
        //     foreach(GameObject tsCube in playerController.tsCubes){
        //         Transform cubeTransform = tsCube.transform.Find("Cube");  
        //         Renderer renderer = cubeTransform.GetComponent<Renderer>();
        //         renderer.material.color = new Color(0f, 0f, 0f);
        //         renderer.material.SetColor("_EmissionColor", new Color(0f, 0f,0f));
        //         renderer.material.DisableKeyword("_EMISSION");
        //     }
        //     tempCodeis=2;
        // }
        // ---- 5) 下落速度（如需要再启用） ----
        // playerController.down1_speed = Mathf.Lerp(minSpeed, maxSpeed, t);
    }

    // -----------------------
    // 能量事件对外接口
    // -----------------------

    /// <summary>
    /// 消除成功：加能量
    /// </summary>
    public void AddEliminateEnergy()
    {
        energy = Mathf.Clamp(energy + 10, 0, maxEnergy);
    }

    /// <summary>
    /// 掉落但没有消除：减能量
    /// </summary>
    public void LoseEnergy()
    {
        energy = Mathf.Clamp(energy - 2, 0, maxEnergy);
    }
}
