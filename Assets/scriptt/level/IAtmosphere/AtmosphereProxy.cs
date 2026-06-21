using System;
using System.Collections.Generic;
using UnityEngine;
using System.Collections;
using DG.Tweening;
public static class AtmosphereProxy
{
    // 当前激活的气氛实例
    private static IAtmosphereController current;

    // 场景里气氛类注册自己
    public static void Register(IAtmosphereController instance)
    {
        current = instance;
    }

    public static void LoadLevelTracks(int index)
    {
        if(current != null)
            current.LoadLevelTracks(index);
        else
            Debug.Log("没有注册任何气氛类");
    }
    public static void SetMusicLevel(int level)
    {
        if (current != null)
            current.SetMusicLevel(level);
        else
            Debug.Log("没有注册任何气氛类");
    }
    public static void OnDrum()
    {
        if (current != null)
            current.OnDrum();
        else
            Debug.Log("没有注册任何气氛类");
    }
    public static void SetTracksPitch(float pitch)
    {
        if (current != null)
            current.SetTracksPitch(pitch);
        else
            Debug.Log("没有注册任何气氛类");
        
    }
    public static void VictoryFinish()
    {
        if (current != null)
            current.VictoryFinish();
        else
            Debug.Log("没有注册任何气氛类");
    }
    public static void SetTheme(Color color)
    {
        if (current != null)
            current.SetTheme(color);
        else
            Debug.Log("没有注册任何气氛类");
    }
    
}
