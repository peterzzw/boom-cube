using UnityEngine;
using System.Collections;
using DG.Tweening;
public interface IAtmosphereController
{
    void LoadLevelTracks(int index);
    void SetMusicLevel(int level);
    void OnDrum();
    void SetTracksPitch(float value);
    void VictoryFinish();
    void SetTheme(Color color);
}
