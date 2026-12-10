using UnityEngine;

public class StereoCameraSetup : MonoBehaviour
{
    [Header("カメラの参照")]
    [SerializeField] private Camera leftCamera;
    [SerializeField] private Camera rightCamera;

    [Header("立体視パラメータ")]
    [Tooltip("瞳孔間距離（メートル）。標準: 0.063m")]
    [Range(0.001f, 0.2f)] public float ipd = 0.063f;

    [Tooltip("交差モードを使用するか（OFFで完全平行）")]
    public bool useConvergence = false;

    [Tooltip("焦点（収束）距離（メートル）")]
    [Range(0.1f, 10f)] public float convergenceDistance = 2.0f;

    void Update()
    {
        // テスト用リアルタイム調整（キー操作）
        if (Input.GetKey(KeyCode.Q)) ipd = Mathf.Max(0.001f, ipd - 0.005f * Time.deltaTime);
        if (Input.GetKey(KeyCode.E)) ipd += 0.005f * Time.deltaTime;
        
        if (Input.GetKey(KeyCode.R)) convergenceDistance = Mathf.Max(0.1f, convergenceDistance - 0.5f * Time.deltaTime);
        if (Input.GetKey(KeyCode.F)) convergenceDistance += 0.5f * Time.deltaTime;

        ApplyCameraSettings();
    }

    private void ApplyCameraSettings()
    {
        if (leftCamera == null || rightCamera == null) return;

        // 1. 位置の設定（原点から左右均等）
        leftCamera.transform.localPosition = new Vector3(-ipd / 2.0f, 0f, 0f);
        rightCamera.transform.localPosition = new Vector3(ipd / 2.0f, 0f, 0f);

        // 2. 回転（角度）の設定
        if (useConvergence && convergenceDistance > 0.05f)
        {
            // 注視点に向けて左右カメラを内向きにする
            Vector3 focusPoint = transform.position + transform.forward * convergenceDistance;
            leftCamera.transform.LookAt(focusPoint);
            rightCamera.transform.LookAt(focusPoint);
        }
        else
        {
            // 完全平行
            leftCamera.transform.localRotation = Quaternion.identity;
            rightCamera.transform.localRotation = Quaternion.identity;
        }
    }
}