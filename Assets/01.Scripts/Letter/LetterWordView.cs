using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>편지 속 단어 하나. 누르면 자기 번호를 알린다.</summary>
public class LetterWordView : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _wordText;
    [SerializeField] private TMP_Text _roleText;
    [SerializeField] private GameObject _underline;
    [SerializeField] private GameObject _mask;

    private int _index;

    public event Action<int> Clicked;
    public RectTransform RectTransform => (RectTransform)transform;

    private void Awake() => _button.onClick.AddListener(OnClicked);
    private void OnDestroy() => _button.onClick.RemoveListener(OnClicked);

    /// <summary>글자에 맞춘 폭을 돌려준다.</summary>
    public float Setup(int index, string text, string role, bool isLocked, float horizontalPadding)
    {
        _index = index;
        _wordText.text = text;
        _roleText.text = role;
        _button.interactable = !isLocked;
        SetMasked(false);
        return _wordText.GetPreferredValues(text).x + horizontalPadding * 2f;
    }

    public void SetMasked(bool isMasked)
    {
        _mask.SetActive(isMasked);
        _underline.SetActive(_button.interactable && !isMasked);
    }

    private void OnClicked() => Clicked?.Invoke(_index);
}
