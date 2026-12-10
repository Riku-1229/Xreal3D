using UnityEngine;

public class SBSResolutionManager : MonoBehaviour
{
    void Awake()
    {
        // 3840x1080 のフルスクリーン（Windowed Fullscreen）に設定
        Screen.SetResolution(3840, 1080, FullScreenMode.FullScreenWindow);
    }
}