using UnityEngine;
using System;
using System.Collections;

public class LoopCountdown : MonoBehaviour
{
    public static LoopCountdown Instance;

    [Header("倒计时总秒数")]
    public float countdownTime = 10f;

    [Header("当前倒计时")]
    public float currentTime;

    private Coroutine countdownRoutine;

    // 外部方法回调
    public Action externalCallback;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        StartCountdown();
    }

    /// <summary>
    /// 开始或重置倒计时
    /// </summary>
    public void StartCountdown()
    {
        if (countdownRoutine != null)
            StopCoroutine(countdownRoutine);

        currentTime = countdownTime;
        countdownRoutine = StartCoroutine(CountdownLoop());
    }

    private IEnumerator CountdownLoop()
    {
        while (true)
        {
            while (currentTime > 0f)
            {
                currentTime -= Time.deltaTime;
                yield return null;
            }

            // 先执行自身逻辑
            InternalLogic();

            // 再执行外部回调
            externalCallback?.Invoke();

            // 重置倒计时
            currentTime = countdownTime;
        }
    }

    /// <summary>
    /// 内部逻辑处理方法
    /// </summary>
    private void InternalLogic()
    {
        Debug.Log("倒计时到0，自身内部逻辑处理");
        // 在这里处理倒计时到0后的内部事件
    }

    /// <summary>
    /// 外部方法可调用，重置倒计时
    /// </summary>
    public void ResetCountdown()
    {
        StartCountdown();
    }
}
