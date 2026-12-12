using System;
using UnityEngine;

/// <summary>고정점에서 끝점까지 휘는 머리카락이나 리본 하나.</summary>
[Serializable]
public class LetterSwayPart
{
    public string name;
    [Tooltip("움직이지 않는 쪽")] public Vector2 anchor;
    [Tooltip("가장 크게 흔들리는 쪽")] public Vector2 tip;
    [Min(1f)] public float radius = 20f;
    [Tooltip("끝점이 움직이는 거리")] public float amplitude = 4f;
    [Tooltip("한 번 흔들리는 시간(초)"), Min(0.1f)] public float period = 3f;
    [Tooltip("끝이 늦게 따라오는 정도"), Range(0f, 3f)] public float lag = 1f;
}

[Serializable]
public class LetterEyePart
{
    [Tooltip("눈 가운데")] public Vector2 center;
    [Tooltip("눈 크기의 절반")] public Vector2 halfSize;
}

/// <summary>
/// 주인공 그림의 어느 부분이 어떻게 움직이는지 적은 표. 좌표는 referenceSize 크기 그림의 왼쪽 위에서 잰다.
/// 자세가 같으면 더 큰 그림으로 바꿔도 그대로 맞는다.
/// </summary>
[CreateAssetMenu(menuName = "Letter/Hero Motion")]
public class LetterHeroMotion : ScriptableObject
{
    public Vector2 referenceSize = new(216f, 290f);
    [Tooltip("메시 한 칸의 크기"), Min(1f)] public float cellSize = 4f;

    [Header("Breath")]
    public float breathHeight = 2f;
    [Min(0.1f)] public float breathPeriod = 3.8f;
    [Tooltip("이 높이부터 위로 갈수록 올라간다")] public float breathBottom = 280f;
    public float breathTop = 150f;

    [Header("Head")]
    public Vector2 neck = new(148f, 126f);
    [Tooltip("이 높이 위는 머리와 함께 움직인다")] public float headFull = 104f;
    [Tooltip("이 높이 아래는 머리를 따라가지 않는다")] public float headNone = 136f;
    public float headAngle = 1.4f;
    public Vector2 headShift = new(1.5f, 0.8f);

    [Header("Blink")]
    public LetterEyePart[] eyes = Array.Empty<LetterEyePart>();
    [Tooltip("다음 깜빡임까지의 시간 범위(초)")] public Vector2 blinkInterval = new(2.2f, 5.5f);
    [Min(0.05f)] public float blinkDuration = 0.2f;

    [Header("Sway")]
    public LetterSwayPart[] parts = Array.Empty<LetterSwayPart>();
}
