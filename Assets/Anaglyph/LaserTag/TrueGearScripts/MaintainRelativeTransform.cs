using UnityEngine;

public class MaintainRelativeTransform : MonoBehaviour
{
    // 目标物体，在Inspector中指定
    public Transform targetObject;

    // 存储初始的相对位置和Y轴旋转
    private Vector3 initialRelativePosition;
    private float initialRelativeYRotation;

    void Start()
    {
        // 确保目标物体已指定
        if (targetObject != null)
        {
            // 获取相对位置（自身位置相对于目标物体的位置）
            initialRelativePosition = transform.position - targetObject.position;

            // 获取Y轴相对旋转（自身Y轴旋转减去目标物体Y轴旋转）
            initialRelativeYRotation = transform.eulerAngles.y - targetObject.eulerAngles.y;
        }
        else
        {
            Debug.LogError("请在Inspector中指定目标物体！");
        }
    }

    void LateUpdate()
    {
        // 确保目标物体存在
        if (targetObject != null)
        {
            // 保持相对位置：自身位置 = 目标位置 + 初始相对位置
            transform.position = targetObject.position + initialRelativePosition;

            // 保持Y轴相对旋转：自身Y轴旋转 = 目标Y轴旋转 + 初始相对Y轴旋转
            Vector3 newRotation = transform.eulerAngles;
            newRotation.y = targetObject.eulerAngles.y + initialRelativeYRotation;
            transform.eulerAngles = newRotation;
        }
    }
}