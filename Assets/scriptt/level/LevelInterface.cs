
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using TMPro;
using DG.Tweening;
public interface LevelInterface
{
    void startGame();  // 接口里只声明方法，不写实现
    void PlayDownMusic1();//落地
    void PlayDownMusic2();//落地
    bool KillMusic();//落地
    bool DownMusic();
    void KillflyMusic();
    void MusicDong();//鼓点
    bool checkOver();
    void Victory();
    void Defeat();
    void PlayBoom(List<GameObject> list);
}
