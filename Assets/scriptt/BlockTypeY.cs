using System.Collections.Generic;
using UnityEngine;

    
    public class BlockDataY
    {
        // 使用字典来存储方块数据
        private static readonly Dictionary<BlockType, List<List<Vector3>>> blockData = new Dictionary<BlockType, List<List<Vector3>>>()
        {
            { BlockType.TYPE_L, new List<List<Vector3>> {
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(-1,0, 0), new Vector3(-2,0, 0), new Vector3(-2,0, 1) },
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 0, 1), new Vector3(0, 0, 2), new Vector3(-1, 0, 2) },
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 0, 1), new Vector3(-1, 0, 0), new Vector3(-2, 0, 0) },
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(-1, 0, 0), new Vector3(-1, 0, 1), new Vector3(-1, 0, 2) }
            }},

            { BlockType.TYPE_T, new List<List<Vector3>> {
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, -1), new Vector3(0, 0, 1) },
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(-1,0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, -1) },
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 0, 1), new Vector3(0, 0, -1), new Vector3(-1, 0, 0) },
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(-1 ,0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1) }
            }},

            { BlockType.TYPE_Z, new List<List<Vector3>> {
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 0, -1), new Vector3(-1, 0, 0), new Vector3(-1,0, 1) },
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, -1), new Vector3(-1,0, -1) }
            }},
            { BlockType.TYPE_I, new List<List<Vector3>> {
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 0, 1), new Vector3(0,0, 2), new Vector3(0, 0, 3) },
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(2, 0, 0), new Vector3(3, 0, 0) }
            }},
            { BlockType.TYPE_O, new List<List<Vector3>> {
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1), new Vector3(1, 0, 1) }
            }}
        };

        // 获取指定方块类型的数据
        public static List<List<Vector3>> GetBlockData(BlockType blockType)
        {
            if (blockData.ContainsKey(blockType))
            {
                return blockData[blockType];
            }
            return null; // 如果没有找到该类型
        }
    }

