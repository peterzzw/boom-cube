using System.Collections.Generic;
using UnityEngine;

    // 定义枚举，用来标识不同类型的方块
    public enum BlockType
    {
        TYPE_L,
        TYPE_T,
        TYPE_Z,
        TYPE_I,
        TYPE_O
    }

    public class BlockDataX
    {
        // 使用字典来存储方块数据
        private static readonly Dictionary<BlockType, List<List<Vector3>>> blockData = new Dictionary<BlockType, List<List<Vector3>>>()
        {
            { BlockType.TYPE_L, new List<List<Vector3>> {
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, -1, 0), new Vector3(0, -2, 0), new Vector3(1, -2, 0) },
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(2, 0, 0), new Vector3(2, -1, 0) },
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, -1, 0), new Vector3(0, -2, 0) },
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, -1, 0), new Vector3(1, -1, 0), new Vector3(2, -1, 0) }
            }},
            
            { BlockType.TYPE_T, new List<List<Vector3>> {
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 1, 0), new Vector3(-1, 0, 0), new Vector3(1, 0, 0) },
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, -1, 0), new Vector3(0, 1, 0), new Vector3(-1, 0, 0) },
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(-1, 0, 0), new Vector3(0, -1, 0) },
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, -1, 0), new Vector3(0, 1, 0), new Vector3(1, 0, 0) }
            }},
            
            { BlockType.TYPE_Z, new List<List<Vector3>> {
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(-1, 0, 0), new Vector3(0, -1, 0), new Vector3(1, -1, 0) },
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 1, 0), new Vector3(-1, 0, 0), new Vector3(-1, -1, 0) }
            }},
            { BlockType.TYPE_I, new List<List<Vector3>> {
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(2,0, 0), new Vector3(3, 0, 0) },
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 1, 0), new Vector3(0, 2, 0), new Vector3(0, 3, 0) }
            }},
            { BlockType.TYPE_O, new List<List<Vector3>> {
                new List<Vector3> { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, -1, 0), new Vector3(1, -1, 0) }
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

