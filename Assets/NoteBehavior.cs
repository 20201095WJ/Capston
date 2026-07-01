using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NoteBehavior : MonoBehaviour
{
    private float targetTimeMs; // 이 노트가 판정선에 도달해야 하는 시간
    private float noteSpeed;    // 노트 이동 속도
    private float hitLineY;     // 판정선의 Y 좌표
    private float durationMs;   // 롱노트일 경우 지속 시간 (ms)

    public bool isBeingHit = false; // 현재 판정 중인가 (롱노트용)

    private Vector3 initialScale;   // 롱노트의 원래 크기 저장용

    // ChartManager에서 생성 시 호출하는 초기화 함수
    public void Initialize(float targetTime, float speed, float lineY, float duration)
    {
        targetTimeMs = targetTime;
        noteSpeed = speed;
        hitLineY = lineY;
        durationMs = duration;
        initialScale = transform.localScale;

        // 롱노트라면 길이를 미리 늘려줌
        if (durationMs > 0)
        {
            float length = (durationMs / 1000f) * noteSpeed;
            transform.localScale = new Vector3(initialScale.x, length, initialScale.z);
        }
    }

    void Update()
    {
        // ChartManager의 현재 시간을 가져옴
        float currentTime = ChartManager.CurrentTimeMs;

        // 1. 롱노트가 판정 중일 때 (판정선에 고정되어 깎이는 연출)
        if (isBeingHit && durationMs > 0)
        {
            float remainingTime = (targetTimeMs + durationMs) - currentTime;

            if (remainingTime > 0)
            {
                // Y축 스케일을 남은 시간에 비례해서 줄임
                float newScaleY = (remainingTime / 1000f) * noteSpeed;
                transform.localScale = new Vector3(initialScale.x, newScaleY, initialScale.z);

                // 위치를 판정선(hitLineY)에 고정시키되, 스케일이 줄어드는 만큼 Y축 위치 보정
                // (노트의 Pivot이 중심일 경우를 대비한 보정)
                transform.position = new Vector3(transform.position.x, hitLineY + (newScaleY / 2f), transform.position.z);
            }
        }
        // 2. 일반적인 노트 이동 (판정 전까지 아래로 이동)
        else
        {
            float timeDiff = targetTimeMs - currentTime;
            float yPos = hitLineY + (timeDiff / 1000f) * noteSpeed;

            // 롱노트라면 앞부분(헤드)이 판정선에 닿을 때까지 이동
            if (durationMs > 0)
            {
                float currentScaleY = transform.localScale.y;
                transform.position = new Vector3(transform.position.x, yPos + (currentScaleY / 2f), transform.position.z);
            }
            else
            {
                // 단타 노트 이동
                transform.position = new Vector3(transform.position.x, yPos, transform.position.z);
            }
        }

        // ==========================================================
        // 3. 판정선을 넘어간 노트 투명화 처리
        // ==========================================================

        // 롱노트의 경우 꼬리(중심점 보정)까지 완전히 판정선을 넘었는지 확인하기 위해
        // 단타는 본인 위치, 롱노트는 맨 윗부분(yPos)을 기준으로 계산합니다.
        float checkY = (durationMs > 0) ? transform.position.y - (transform.localScale.y / 2f) : transform.position.y;

        if (checkY < hitLineY)
        {
            // SpriteRenderer를 사용하는 경우
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                Color c = sr.color;
                // Time.deltaTime * 20f 속도로 투명도(Alpha)를 0으로 깎아냅니다.
                c.a = Mathf.Lerp(c.a, 0f, Time.deltaTime * 20f);
                sr.color = c;
            }

            // 만약 UI Canvas의 Image 컴포넌트로 노트를 만드셨다면 아래 주석을 풀고 사용하세요!
            /*
            UnityEngine.UI.Image img = GetComponent<UnityEngine.UI.Image>();
            if (img != null)
            {
                Color c = img.color;
                c.a = Mathf.Lerp(c.a, 0f, Time.deltaTime * 20f);
                img.color = c;
            }
            */
        }
    }
}