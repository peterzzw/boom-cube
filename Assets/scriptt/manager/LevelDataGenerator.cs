using UnityEngine;

public static class LevelDataGenerator
{

    public delegate void LevelGenerator();
    public static void GenerateLevel1() {
        int xishu =  GameConfig.LEVEL_STAR_REQUIREMENTS[StatusContant.levelIndex-1];
        int[] leftTimes = { 150, 120 };
        int[] finishNums = {10, 10 };
        int[] createNums = {2, 10 };
        int[] heights = {4,2,3};
        StatusContant.levelDatas.Clear();
        StatusContant.levelInfoDatas.Clear();
         
        int time = leftTimes[xishu-1];
        int finishNum = finishNums[xishu-1];
        int createNum = createNums[xishu-1];
        int height = heights[xishu-1];
        StatusContant.levelDatas.AddRange(new int[] {xishu,time,finishNum,createNum,height});
        StatusContant.levelInfoDatas.AddRange(new int[] {time,finishNum,createNum});
    }
    public static void GenerateLevel2() {
        int[] leftTimes = { 200, 3 };
        int[] boxNums = { 3, 10 };
        int[] heights = {1,2,3};
        int[] cubeNums = { 5, 10 };
        StatusContant.levelDatas.Clear();
        StatusContant.levelInfoDatas.Clear();
        int xishu =  GameConfig.LEVEL_STAR_REQUIREMENTS[StatusContant.levelIndex-1]; 
        int time = leftTimes[xishu-1];
        int boxnum = boxNums[xishu-1];
        int height = heights[xishu-1];
        int finishNum = CubePositionGenerator.GetTargetEliminationCount(xishu);
        StatusContant.levelDatas.AddRange(new int[] {time,boxnum,height});
        StatusContant.levelInfoDatas.AddRange(new int[] {time,boxnum});
        
    }
    public static void GenerateLevel3() { 
        int[] leftTimes = { 120, 3 };
        int[] combetime = {3,4,5,8,10};
        int[] cubeNums = {20, 10 };
        int[] heights = {2,2,3};
        StatusContant.levelDatas.Clear();
        StatusContant.levelInfoDatas.Clear();
        int xishu =  GameConfig.LEVEL_STAR_REQUIREMENTS[StatusContant.levelIndex-1]; 
        int time = leftTimes[xishu-1];
        int finishNum = combetime[xishu-1];
        int cubeNum = cubeNums[xishu-1];
        int height = heights[xishu-1];
        StatusContant.levelDatas.AddRange(new int[] {time,cubeNum,finishNum,height});
        StatusContant.levelInfoDatas.AddRange(new int[] {finishNum,time});
        
    }
    public static void GenerateLevel4() { 
        int value = Random.Range(1, 3);
        int xz=0;
        if(value==1){//x固定
            xz = Random.Range(-3, 6);
        }
        if(value==2){//z固定
            xz = Random.Range(-3, 6);
        }
        int[] leftTimes = { 100, 3 };
        int[] heights = {1,2,3};
        int xishu =  GameConfig.LEVEL_STAR_REQUIREMENTS[StatusContant.levelIndex-1]; 
        int time = leftTimes[xishu-1];
        int[] cubeNums = {5, 10 };
        int[] finishNums = { 50, 10 };
        int cubeNum = cubeNums[xishu-1];
        int finishNum = finishNums[xishu-1];
        int height = heights[xishu-1];
        StatusContant.levelDatas.Clear();
        StatusContant.levelInfoDatas.Clear();
        StatusContant.levelDatas.AddRange(new int[] {value,xz,time,cubeNum,finishNum,height});
        StatusContant.levelInfoDatas.AddRange(new int[] {finishNum,time});
        Debug.Log("生成第3关数据"); 
    }
    public static void GenerateLevel5() {
        int[] leftTimes = { 60, 3 };
        int[] killNums = {10,10};
        int[] heights = {5,2,3};
        int[] cubeNums = {10, 10 };
        StatusContant.levelDatas.Clear();
        StatusContant.levelInfoDatas.Clear();
        int xishu =  GameConfig.LEVEL_STAR_REQUIREMENTS[StatusContant.levelIndex-1]; 
        int time = leftTimes[xishu-1];
        int finishNum = killNums[xishu-1];
        int height = heights[xishu-1];
        int cubeNum = cubeNums[xishu-1];
        StatusContant.levelDatas.AddRange(new int[] {xishu,time,finishNum,height,cubeNum});
        StatusContant.levelInfoDatas.AddRange(new int[] {time,finishNum});
    }
    public static void GenerateLevel6() {
        int xishu =  GameConfig.LEVEL_STAR_REQUIREMENTS[StatusContant.levelIndex-1];
        int[] leftTimes = { 100, 120 };
        int[] finishNums = { 5, 10 };
        int[] createNums = { 5, 10 };
        int[] heights = { 2, 3 };
        StatusContant.levelDatas.Clear();
        StatusContant.levelInfoDatas.Clear();
         
        int time = leftTimes[xishu-1];
        int finishNum = finishNums[xishu-1];
        int createNum = createNums[xishu-1];
        int height = heights[xishu-1];
        StatusContant.levelDatas.AddRange(new int[] {xishu,time,finishNum,createNum,height});
        StatusContant.levelInfoDatas.AddRange(new int[] {time,finishNum,height,createNum});
    }
    public static void GenerateLevel7() {
        int xishu =  GameConfig.LEVEL_STAR_REQUIREMENTS[StatusContant.levelIndex-1];
        int[] leftTimes = { 100, 120 };
        int[] finishNums = { 5, 10 };
        int[] createNums = { 5, 10 };
        StatusContant.levelDatas.Clear();
        StatusContant.levelInfoDatas.Clear();
         
        int time = leftTimes[xishu-1];
        int finishNum = finishNums[xishu-1];
        int createNum = createNums[xishu-1];
        StatusContant.levelDatas.AddRange(new int[] {xishu,time,finishNum});
        StatusContant.levelInfoDatas.AddRange(new int[] {time,finishNum});
    }
    public static void GenerateLevel8() {
        int xishu =  GameConfig.LEVEL_STAR_REQUIREMENTS[StatusContant.levelIndex-1];
        int[] leftTimes = { 100, 120 };
        int[] finishNums = { 5, 10 };
        int[] changeHeights = { 2, 4 };
        StatusContant.levelDatas.Clear();
        StatusContant.levelInfoDatas.Clear();
         
        int time = leftTimes[xishu-1];
        int finishNum = finishNums[xishu-1];
        int changeHeight = changeHeights[xishu-1];
        StatusContant.levelDatas.AddRange(new int[] {xishu,time,finishNum,changeHeight});
        StatusContant.levelInfoDatas.AddRange(new int[] {time,finishNum});
    }
    public static void GenerateLevel9() {
        int xishu =  GameConfig.LEVEL_STAR_REQUIREMENTS[StatusContant.levelIndex-1];
        int[] leftTimes = { 100, 120 };
        int[] finishNums = { 5, 10 };
        int[] createNums = { 5, 10 };
        StatusContant.levelDatas.Clear();
        StatusContant.levelInfoDatas.Clear();
         
        int time = leftTimes[xishu-1];
        int finishNum = finishNums[xishu-1];
        int createNum = createNums[xishu-1];
        StatusContant.levelDatas.AddRange(new int[] {xishu,time,finishNum});
        StatusContant.levelInfoDatas.AddRange(new int[] {time,finishNum});
    }
    // ... 一直到 GenerateLevel10()

    public static LevelGenerator[] LevelGenerators = new LevelGenerator[]
    {
        GenerateLevel1,
        GenerateLevel2,
        GenerateLevel3,
        GenerateLevel4,
        GenerateLevel5,
        GenerateLevel6,
        GenerateLevel7,
        GenerateLevel8,
        GenerateLevel9
    };
}
