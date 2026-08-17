using UnityEngine;

public class NoteBehavior : MonoBehaviour
{
    private float targetTimeMs;
    private float noteSpeed;
    private float hitLineY;
    private float durationMs;

    public bool isBeingHit = false;

    private float holdLength;
    private Vector3 initialScale;
    private SpriteRenderer noteRenderer;
    private Color baseColor = Color.white;

    public void Initialize(float targetTime, float speed, float lineY, float duration)
    {
        targetTimeMs = targetTime;
        noteSpeed = speed;
        hitLineY = lineY;
        durationMs = duration;
        initialScale = transform.localScale;
        noteRenderer = GetComponent<SpriteRenderer>();
        if (noteRenderer != null) baseColor = noteRenderer.color;

        if (durationMs > 0)
        {
            holdLength = (durationMs / 1000f) * noteSpeed;
            transform.localScale = new Vector3(initialScale.x, holdLength, initialScale.z);
        }
    }

    void Update()
    {
        float currentTime = ChartManager.CurrentTimeMs;

        if (durationMs <= 0f)
        {
            UpdateTapNote(currentTime);
            return;
        }

        if (isBeingHit)
        {
            UpdateHoldingLongNote(currentTime);
            return;
        }

        UpdateLongNoteDrop(currentTime);
        if (transform.position.y < hitLineY)
        {
            SetAlpha(0f);
        }
    }

    void UpdateTapNote(float currentTime)
    {
        float timeDiff = targetTimeMs - currentTime;
        float yPos = hitLineY + (timeDiff / 1000f) * noteSpeed;
        transform.position = new Vector3(transform.position.x, yPos, transform.position.z);

        if (yPos < hitLineY)
        {
            SetAlpha(0f);
        }
    }

    void UpdateLongNoteDrop(float currentTime)
    {
        float timeDiff = targetTimeMs - currentTime;
        float yPos = hitLineY + (timeDiff / 1000f) * noteSpeed;
        float currentLength = holdLength > 0 ? holdLength : 0.001f;
        transform.position = new Vector3(transform.position.x, yPos + (currentLength / 2f), transform.position.z);
    }

    void UpdateHoldingLongNote(float currentTime)
    {
        float remainingTime = (targetTimeMs + durationMs) - currentTime;
        remainingTime = Mathf.Max(0f, remainingTime);

        float holdProgress = durationMs > 0f ? (remainingTime / durationMs) : 0f;
        float newScaleY = holdLength * holdProgress;

        transform.localScale = new Vector3(initialScale.x, newScaleY, initialScale.z);
        float anchoredY = hitLineY + (newScaleY / 2f);
        transform.position = new Vector3(transform.position.x, anchoredY, transform.position.z);

        if (noteRenderer != null)
        {
            noteRenderer.color = baseColor;
        }
    }

    void SetAlpha(float targetAlpha)
    {
        if (noteRenderer == null) return;

        Color c = noteRenderer.color;
        c.a = Mathf.Lerp(c.a, targetAlpha, Time.deltaTime * 20f);
        noteRenderer.color = c;
    }
}
