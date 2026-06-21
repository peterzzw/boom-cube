using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;



public interface MusicInterface
{
    int id { get; }
    void PlayAllAudio();  // 接口里只声明方法，不写实现
    void stopAllAudio();  // 接口里只声明方法，不写实现
    void PlayDownMusic1();
    void PlayDownMusic2();
    void KillMusic(int index);
    void KillflyMusic();
    void PlayBoomMusic();
    void PlayMoveMusic();
}
