using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 편집할 때는 화면들을 씬에 나란히 펼쳐 두고, 실행하면 게임에서 쓰는 자리로 옮긴다.
/// 펼친 화면이 잘리지 않게 씬에서는 화면 자르기를 꺼 둔다.
/// </summary>
[RequireComponent(typeof(RectMask2D))]
public class LetterScreenLayout : MonoBehaviour
{
    [Serializable]
    private struct ScreenSlot
    {
        public RectTransform screen;
        [Tooltip("실행할 때의 위치. 씬에 놓인 위치는 편집용이라 게임에 영향이 없다.")]
        public Vector2 playPosition;
    }

    [SerializeField] private ScreenSlot[] _screens = Array.Empty<ScreenSlot>();

    private void Awake()
    {
        GetComponent<RectMask2D>().enabled = true;
        foreach (ScreenSlot slot in _screens) slot.screen.anchoredPosition = slot.playPosition;
    }
}
