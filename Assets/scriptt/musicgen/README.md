# MIT MusicGen（本地程序化配乐）

纯 **MIT** 许可的本地配乐工具，**不使用** Meta MusicGen 预训练权重（那些是 CC-BY-NC，不可商用），也**不依赖** Unity Sentis（本工程为 Unity 2021.3，无法直接跑官方 Sentis MusicGen）。

## 8-bit 游戏音效（落地 / 变换 / 移动 / 消除）

菜单：`Tools → MIT MusicGen → Export 8-bit SFX (Land/Transform/Move/Clear)`

导出目录：`Assets/Resources/Sfx/8bit/`

| 文件 | 用途 |
|------|------|
| `land.wav` | 方块落地 |
| `transform.wav` | 方块变换 |
| `move.wav` | 方块移动 |
| `clear.wav` | 消除（脉冲波 + 失真） |

运行时 `MitBitSfxInstaller` 会自动注入 `MusicMain`（无需改场景）。音色为经典方波脉冲，消除带折波失真。

说明：这是 **MIT 程序化 8-bit 合成**，不是 MusicGen-Small 神经网络权重（那些通常不可商用，且本工程 Unity 2021.3 无法跑 Sentis）。

## 怎么用（关卡 BGM）

1. Unity 菜单：`Tools → MIT MusicGen → Open Generator`
2. 选预设 / 填 prompt → **Generate + Preview** 预听
3. **Export Main_Audio.wav** 导出到  
   `Assets/Resources/music/Level_{id}/Main_Audio.wav`
4. 快捷：`Tools → MIT MusicGen → Export Level 2 BoomCubeEnergy`

局内加载已支持单曲模式：若存在 `Main_Audio`，`FourStemMusicController` 只播这一条，气氛档位只调其音量。

## 预设

| Preset | 风格 |
|--------|------|
| BoomCubeEnergy | 偏快电子，适合消块高潮 |
| ChillPuzzle | 慢速轻松 |
| Cyberpunk | 赛博朋克：暗调霓虹、锯齿/窄脉冲、偏快 |

## 文件

- `MitProceduralMusicGen.cs` — 生成 PCM / AudioClip
- `WavWriter.cs` — 写 16-bit mono WAV
- `Editor/MitMusicGenWindow.cs` — 编辑器窗口
- `LICENSE` — MIT
