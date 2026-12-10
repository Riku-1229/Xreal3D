using UnityEngine;
using System.Collections.Generic;

public class SunglassesTiltTracker : MonoBehaviour
{
    [Header("Webカメラ設定")]
    public int webcamIndex = 0;
    public Vector2Int requestedResolution = new Vector2Int(640, 480);

    [Header("トラッキング設定")]
    public float sensitivity = 1.0f;
    public float smoothSpeed = 8.0f;
    public bool invertRoll = false;

    [Header("震え（ジャッター）抑制")]
    [Tooltip("ノイズ除去のためのフレーム移動平均サンプル数")]
    [Range(1, 15)]
    public int frameSmoothingWindow = 5;

    [Header("サングラス検出フィルター（暗色判定）")]
    [Tooltip("明度（Value）の上限。これより暗いピクセルをサングラスとして抽出")]
    [Range(0.0f, 0.4f)]
    public float maxSunglassesBrightness = 0.25f;

    private WebCamTexture webCamTexture;
    private Color32[] pixelData;

    private float baseRoll = 0f;
    private float currentRoll = 0f;
    private bool isBaseSet = false;

    private Queue<float> rollHistory = new Queue<float>();
    private float filteredRoll;
    private Quaternion initialRotation;

    void Start()
    {
        initialRotation = transform.localRotation;
        InitWebCam();
    }

    void InitWebCam()
    {
        WebCamDevice[] devices = WebCamTexture.devices;
        if (devices.Length == 0) return;

        int index = Mathf.Clamp(webcamIndex, 0, devices.Length - 1);
        webCamTexture = new WebCamTexture(devices[index].name, requestedResolution.x, requestedResolution.y, 30);
        webCamTexture.Play();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            Recenter();
        }

        ProcessWebCamFrame();

        float roll = Mathf.DeltaAngle(baseRoll, currentRoll) * (invertRoll ? -1 : 1) * sensitivity;
        Quaternion targetRotation = initialRotation * Quaternion.Euler(0f, 0f, roll);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, Time.deltaTime * smoothSpeed);
    }

    private void ProcessWebCamFrame()
    {
        if (webCamTexture == null || !webCamTexture.didUpdateThisFrame) return;

        int width = webCamTexture.width;
        int height = webCamTexture.height;
        if (width < 100) return;

        if (pixelData == null || pixelData.Length != width * height)
        {
            pixelData = new Color32[width * height];
        }

        webCamTexture.GetPixels32(pixelData);

        float totalWeight = 0;
        float sumX = 0;
        float sumY = 0;

        for (int y = 0; y < height; y += 4)
        {
            for (int x = 0; x < width; x += 4)
            {
                int idx = y * width + x;
                Color32 c = pixelData[idx];

                Color.RGBToHSV(new Color(c.r / 255f, c.g / 255f, c.b / 255f), out _, out _, out float v);

                if (v <= maxSunglassesBrightness)
                {
                    totalWeight += 1.0f;
                    sumX += x;
                    sumY += y;
                }
            }
        }

        if (totalWeight > 30)
        {
            float centerX = sumX / totalWeight;
            float centerY = sumY / totalWeight;

            float covXX = 0, covYY = 0, covXY = 0;

            for (int y = 0; y < height; y += 4)
            {
                for (int x = 0; x < width; x += 4)
                {
                    int idx = y * width + x;
                    Color32 c = pixelData[idx];

                    Color.RGBToHSV(new Color(c.r / 255f, c.g / 255f, c.b / 255f), out _, out _, out float v);

                    if (v <= maxSunglassesBrightness)
                    {
                        float dx = x - centerX;
                        float dy = y - centerY;
                        covXX += dx * dx;
                        covYY += dy * dy;
                        covXY += dx * dy;
                    }
                }
            }

            float rawRoll = Mathf.Atan2(2 * covXY, covXX - covYY) * 0.5f * Mathf.Rad2Deg;

            rollHistory.Enqueue(rawRoll);
            while (rollHistory.Count > frameSmoothingWindow) rollHistory.Dequeue();

            float avgRoll = 0f;
            foreach (var r in rollHistory) avgRoll += r;
            avgRoll /= rollHistory.Count;

            filteredRoll = avgRoll;
            currentRoll = filteredRoll;

            if (!isBaseSet)
            {
                Recenter();
            }
        }
    }

    public void Recenter()
    {
        baseRoll = currentRoll;
        isBaseSet = true;
        rollHistory.Clear();
    }

    void OnDestroy()
    {
        if (webCamTexture != null && webCamTexture.isPlaying)
        {
            webCamTexture.Stop();
        }
    }
}
