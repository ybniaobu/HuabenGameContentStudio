using UnityEngine;

namespace Huaben.Unity.Dialogue
{
    public enum DialogueRuntimeMode
    {
        /// <summary>
        /// 使用压缩稀疏行（Compressed Sparse Row）存储台词出边。
        /// </summary>
        [InspectorName("Compressed Sparse Row (CSR)")]
        Csr,
        
        /// <summary>
        /// 使用按节点下标索引的邻接表存储台词出边。
        /// </summary>
        [InspectorName("Adjacency List")]
        List
    }
}