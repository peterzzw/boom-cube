public interface ITutorialState
{
    void Enter();    // 进入状态时执行
    void Update();   // 每帧更新
    void Exit();     // 离开状态时执行
    bool IsFinished(); // 是否完成该步骤
    void FinishManually();  // ✅ 新增这一行
}