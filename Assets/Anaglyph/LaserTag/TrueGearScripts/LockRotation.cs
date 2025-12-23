using UnityEngine;

namespace Anaglyph.Lasertag
{
    public class LockRotation : MonoBehaviour
    {

        public Transform head;

        //// 存储初始Y轴偏移（身体Y - 头显Y，启动时计算一次）
        //public float bodyXOffset = 0f;
        //public float bodyYOffset = -0.7f;
        //public float bodyZOffset = 0f;

        // 记录初始的本地旋转（相对于父对象的旋转）
        private Quaternion initialLocalRotation;

        // 初始Z轴旋转（用于计算相对旋转）
        //private float initialLocalZRotation;

        // 可选：是否允许Y轴跟随父对象旋转
        public bool allowYAxis = true;
        // Z轴旋转限制角度（±30度）
        //[SerializeField] private float zRotationLimit = 30f;



        [Tooltip("基于头的左右方向偏移比例（正值偏右，负值偏左）")]
        public float xOffsetRatio = 0f;

        [Tooltip("基于头的前后方向偏移比例（正值在前，负值在后）")]
        public float zOffsetRatio = -0.5f;  // 示例：始终在头的后方

        [Tooltip("Y轴固定偏移（不受方向影响）")]
        public float yOffset = -0.7f;  // 示例：身体在头下方70cm


        void Start()
        {
            // 存储初始的本地旋转（相对于父对象）
            initialLocalRotation = transform.localRotation;
            // 记录初始本地Z轴旋转（欧拉角）
            //initialLocalZRotation = initialLocalRotation.eulerAngles.z;

            // 记录初始Y轴偏移（身体在头显下方的距离，启动时已摆放正确）
            //initialYOffset = transform.position.y - transform.parent.position.y;
            //initialZOffset = transform.position.z - transform.parent.position.z;

        }

        void LateUpdate()
        {

            //Vector3 headPosition = head.position;
            //transform.position = new Vector3(
            //    headPosition.x + bodyXOffset,
            //    headPosition.y + bodyYOffset,  // 使用初始计算的Y偏移
            //    headPosition.z + bodyZOffset
            //);

            if (head == null) return;

            // 获取头显当前的水平方向向量（忽略Y轴影响）
            Vector3 headForward = new Vector3(head.forward.x, 0, head.forward.z).normalized;
            Vector3 headRight = new Vector3(head.right.x, 0, head.right.z).normalized;

            // 完全基于当前方向计算偏移
            Vector3 dynamicOffset =
                headRight * xOffsetRatio +  // 左右方向偏移（按比例）
                headForward * zOffsetRatio; // 前后方向偏移（按比例）

            // 计算最终位置
            Vector3 newPosition = head.position + dynamicOffset;
            newPosition.y = head.position.y + yOffset;  // 固定Y轴偏移
            transform.position = newPosition;


            // 获取父对象当前的旋转
            Quaternion parentRotation = head.rotation;

            // 计算目标旋转：父对象旋转 + 初始本地旋转（抵消X、Z轴影响）
            Quaternion targetRotation = parentRotation * initialLocalRotation;

            Vector3 euler = targetRotation.eulerAngles;
            euler.x = initialLocalRotation.eulerAngles.x; // 固定X轴
            euler.z = initialLocalRotation.eulerAngles.z; // 固定Z轴
            targetRotation = Quaternion.Euler(euler);

            // 应用最终旋转
            transform.rotation = targetRotation;
        }
    }
}
