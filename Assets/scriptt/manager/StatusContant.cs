using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class StatusContant
{
    public static int isAutogenerate = 0;//是否自动掉落0：正常随机；1：固定方块
    public static int levelIndex =1;
    public static int GAMESTATUS = 1;
    public static int UPDATEFLAG = 2;
    public static int FLAG = 2;//2是游戏借宿
    public static int CREATECUBENUM = 0;
    public static string ACTIONNAME="";
    public static int startNum = 20;
    public static int soreNum = 0;
    public static int score = 0;
    public static int bleedLength = 1; 
    public static int payLevel =4; 
    public static int FailTypeLevel =5; 
    public static int ShakeFlag = 1; 
    public static int skillStatus = 0; 
    public static int killFlag = 1; 
    public static int TimeStopFlag = 0;
    public static int fireNum = 1;                                                      
    public static int combeNum = 1;
    public static Color cubeColor;
    public static int FILDTYPE=1;
    public static int moveType=2;//以什么方式掉落
    public static int down2_speed=20;
    public static float down1_speed=0.05f;
    public static int isToFuck=1;//2是已经触发第一次消除，1是还未触发，为了用户冷启动

    public static float down1_speedTemp=0.05f;
    public static int down2_speedTemp=20;
    public static List<int> levelDatas = new List<int>();
    public static List<int> levelInfoDatas = new List<int>();
    public static BlockColorType[]  colorTypes;
    public static Dictionary<int, int> skillCounts;
    public static LevelConfig levelConfig;
    public static DifficultyProfile difficultyProfile;
    public static Dictionary<string, bool> lockKeyMap = new Dictionary<string, bool>()
    {
        { "moveLeft", true },
        { "moveRight", false },
        { "moveForward", false },
        { "moveBackward", false },
        { "rotateLeft", false },
        { "rotateRight", false },
        { "lookDown", false },
        { "lookUp", false },
        { "fastDrop", false },
        { "shapeSwitch", false }
    };
    static StatusContant()
    {
        skillCounts = new Dictionary<int, int>();

        // 初始化技能数量
        skillCounts[0] = 2;
        skillCounts[1] = 2;
    }
}