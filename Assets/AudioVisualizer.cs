using UnityEngine;
using UnityEngine.UI;

public class AudioVisualizer : MonoBehaviour
{
    private const float LaneLeft = 96f;
    private const float LaneRight = 672f;
    private const float HorizontalInset = 8f;
    private const float BottomInset = 8f;
    private const float HitLineGap = 2f;
    private const float FallbackMaxHeight = 260f;
    private const float BarSpacing = 2f;

    [Header("연결 설정")]
    public AudioSource audioSource;
    public GameObject barPrefab;

    [Header("비주얼라이저 설정")]
    public int numberOfBars = 64;
    public float heightMultiplier = 50f;
    public float smoothSpeed = 15f;
    [Range(1f, 120f)] public float minHeight = 10f;
    public float barWidth = 15f;

    private RectTransform[] bars;
    private float[] spectrumData = new float[512];
    private float[] barLevels = null;
    private float[] smoothedBarLevels = null;
    private float maxBarHeight = FallbackMaxHeight;
    private float adaptivePeak = 0.0001f;
    private const float MinAdaptivePeak = 0.0001f;

    void Start()
    {
        ResolveAudioSourceIfNeeded(forceRebind: true);

        RectTransform visualizerRect = transform as RectTransform;
        if (visualizerRect == null) return;

        float visualizerWidth = LaneRight - LaneLeft - HorizontalInset * 2f;
        maxBarHeight = CalculateMaxBarHeight();
        visualizerRect.anchorMin = visualizerRect.anchorMax = Vector2.zero;
        visualizerRect.pivot = Vector2.zero;
        visualizerRect.anchoredPosition = new Vector2(LaneLeft + HorizontalInset, BottomInset);
        visualizerRect.sizeDelta = new Vector2(visualizerWidth, maxBarHeight);
        visualizerRect.localScale = Vector3.one;

        HorizontalLayoutGroup layout = GetComponent<HorizontalLayoutGroup>();
        if (layout != null)
        {
            layout.spacing = BarSpacing;
            layout.childAlignment = TextAnchor.LowerCenter;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.enabled = false;
        }

        float availableWidth = LaneRight - LaneLeft - HorizontalInset * 2f;
        barWidth = (availableWidth - BarSpacing * (numberOfBars - 1)) / numberOfBars;
        barLevels = new float[numberOfBars];
        smoothedBarLevels = new float[numberOfBars];

        float initialHeight = GetMinimumHeight();
        float step = barWidth + BarSpacing;
        float startX = barWidth * 0.5f;
        bars = new RectTransform[numberOfBars];
        for (int i = 0; i < numberOfBars; i++)
        {
            GameObject newBar = Instantiate(barPrefab, visualizerRect, false);
            RectTransform barRect = newBar.GetComponent<RectTransform>();
            if (barRect == null) continue;

            bars[i] = barRect;

            Vector2 size = bars[i].sizeDelta;
            size.x = barWidth;
            size.y = initialHeight;
            bars[i].sizeDelta = size;
            bars[i].anchorMin = bars[i].anchorMax = Vector2.zero;
            bars[i].pivot = new Vector2(0.5f, 0f);
            bars[i].anchoredPosition = new Vector2(startX + (i * step), 0f);
            bars[i].localScale = Vector3.one;

            Image barImage = newBar.GetComponent<Image>();
            if (barImage != null) barImage.raycastTarget = false;
        }
    }

    void Update()
    {
        if (bars == null || bars.Length == 0 || bars[0] == null) return;

        ResolveAudioSourceIfNeeded();

        if (audioSource == null || audioSource.clip == null)
        {
            SetIdleHeights();
            return;
        }

        if (!audioSource.isPlaying)
        {
            SetIdleHeights();
            return;
        }

        audioSource.GetSpectrumData(spectrumData, 0, FFTWindow.BlackmanHarris);

        float minimumHeight = GetMinimumHeight();
        float maximumHeight = GetMaximumHeight();
        float framePeak = 0f;
        int pairCount = numberOfBars / 2;
        int sourceBandCount = pairCount + (numberOfBars % 2);
        int binRange = Mathf.Max(1, spectrumData.Length / sourceBandCount);
        float pairSpread = sourceBandCount > 1 ? 1f / (sourceBandCount - 1f) : 0f;
        System.Array.Clear(barLevels, 0, barLevels.Length);
        float frameEnergy = 0f;

        for (int i = 0; i < sourceBandCount; i++)
        {
            int start = i * binRange;
            int end = Mathf.Min(start + binRange, spectrumData.Length);
            float raw = 0f;

            for (int j = start; j < end; j++)
            {
                raw += spectrumData[j];
            }

            float average = raw / (end - start);
            float frequencyBias = Mathf.Lerp(0.08f, 1.7f, Mathf.Pow(i * pairSpread, 0.7f));
            float weighted = average * heightMultiplier * frequencyBias;

            if (numberOfBars % 2 == 1 && i == pairCount)
            {
                int centerBar = pairCount;
                barLevels[centerBar] = weighted;
                if (weighted > framePeak) framePeak = weighted;
            }
            else
            {
                int mirroredOffset = pairCount - 1 - i;
                int leftBar = mirroredOffset;
                int rightBar = numberOfBars - 1 - mirroredOffset;

                barLevels[leftBar] = weighted;
                barLevels[rightBar] = weighted;
            }
        }

        for (int i = 0; i < numberOfBars; i++)
        {
            float farLeft = i > 1 ? barLevels[i - 2] : 0f;
            float farRight = i < numberOfBars - 2 ? barLevels[i + 2] : 0f;
            float left = i > 0 ? barLevels[i - 1] : 0f;
            float right = i < numberOfBars - 1 ? barLevels[i + 1] : 0f;
            float blurred = barLevels[i] * 0.5f + (left + right) * 0.2f + (farLeft + farRight) * 0.05f;
            smoothedBarLevels[i] = blurred;
            frameEnergy += blurred;
            if (blurred > framePeak) framePeak = blurred;
        }

        float averagePeak = numberOfBars > 0 ? frameEnergy / numberOfBars : 0f;
        float balancedPeak = Mathf.Lerp(averagePeak * 2.8f, framePeak, 0.2f);

        if (balancedPeak > MinAdaptivePeak)
        {
            adaptivePeak = Mathf.Lerp(adaptivePeak, balancedPeak, Time.deltaTime * 8f);
        }
        else
        {
            adaptivePeak *= 1f - Time.deltaTime * 4f;
            if (adaptivePeak < MinAdaptivePeak) adaptivePeak = MinAdaptivePeak;
        }

        float peak = adaptivePeak;
        if (peak < MinAdaptivePeak) peak = MinAdaptivePeak;

        for (int i = 0; i < numberOfBars; i++)
        {
            float positionRatio = Mathf.Abs(i - (numberOfBars - 1f) * 0.5f) / ((numberOfBars - 1f) * 0.5f);
            float spreadBoost = Mathf.Lerp(0.55f, 1.9f, positionRatio);
            float normalized = Mathf.Pow(Mathf.Clamp01(smoothedBarLevels[i] * spreadBoost / peak), 0.35f);
            float targetHeight = Mathf.Lerp(minimumHeight, maximumHeight, normalized);

            Vector2 currentSize = bars[i].sizeDelta;
            currentSize.y = Mathf.Lerp(currentSize.y, targetHeight, Time.deltaTime * smoothSpeed);
            bars[i].sizeDelta = currentSize;
        }
    }

    private float CalculateMaxBarHeight()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        Camera camera = Camera.main;
        GameObject hitLine = GameObject.Find("HitLine");
        if (canvas == null || camera == null || hitLine == null)
        {
            return FallbackMaxHeight;
        }

        RectTransform canvasRect = canvas.transform as RectTransform;
        Vector2 screenPoint = camera.WorldToScreenPoint(hitLine.transform.position);
        Camera eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, screenPoint, eventCamera, out Vector2 localPoint))
        {
            return FallbackMaxHeight;
        }

        float hitLineHeight = localPoint.y + canvasRect.rect.height * canvasRect.pivot.y;
        float calculated = hitLineHeight - BottomInset - HitLineGap;
        return Mathf.Max(GetMinimumHeight(), calculated);
    }

    private bool ResolveAudioSourceIfNeeded(bool forceRebind = false)
    {
        if (!forceRebind && audioSource != null && audioSource.isPlaying) return true;

        ChartManager chartManager = FindFirstObjectByType<ChartManager>();
        if (chartManager != null && chartManager.musicSource != null)
        {
            if (chartManager.musicSource != audioSource)
            {
                audioSource = chartManager.musicSource;
            }

            if (audioSource.isPlaying)
            {
                return true;
            }
        }

        AudioSource[] sources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        if (sources == null || sources.Length == 0)
        {
            return audioSource != null;
        }

        for (int i = 0; i < sources.Length; i++)
        {
            AudioSource source = sources[i];
            if (source == null || source.clip == null) continue;

            if (source.isPlaying)
            {
                audioSource = source;
                return true;
            }

            if (audioSource == null || forceRebind)
            {
                audioSource = source;
            }
        }

        if (!forceRebind && audioSource != null && audioSource.isPlaying) return true;
        return audioSource != null;
    }

    private float GetMinimumHeight()
    {
        return Mathf.Max(minHeight, 0.5f);
    }

    private float GetMaximumHeight()
    {
        float minimumHeight = GetMinimumHeight();
        if (maxBarHeight < minimumHeight + 1f) return minimumHeight + 1f;
        return maxBarHeight;
    }

    private void SetIdleHeights()
    {
        float targetHeight = GetMinimumHeight();
        for (int i = 0; i < numberOfBars; i++)
        {
            Vector2 currentSize = bars[i].sizeDelta;
            currentSize.y = Mathf.Lerp(currentSize.y, targetHeight, Time.deltaTime * smoothSpeed);
            bars[i].sizeDelta = currentSize;
        }
    }
}
