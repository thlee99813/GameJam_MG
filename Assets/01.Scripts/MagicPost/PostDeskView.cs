using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PostDeskView : MonoBehaviour
{
    [SerializeField] private GameObject _title, _desk, _ending;
    [SerializeField] private RectTransform _paper;
    [SerializeField] private TMP_Text _progress, _address, _verb, _hint, _preview;
    [SerializeField] private TMP_Text[] _health;
    [SerializeField] private Image[] _meters;
    [SerializeField] private GameObject _body, _send, _receipt;
    [SerializeField] private Button[] _buttons;
    [SerializeField] private TMP_Text[] _words;
    [SerializeField] private GameObject[] _ink;
    [SerializeField] private TMP_Text _result, _next, _returnNotice;
    [SerializeField] private TMP_Text _endingTitle, _summary;
    [SerializeField] private TMP_Text[] _endings;

    private Tween _arrival;

    private void OnDisable() => _arrival?.Kill();

    public void Open(PostStory story, PostSession session)
    {
        _title.SetActive(false);
        _ending.SetActive(false);
        _desk.SetActive(true);
        _arrival?.Kill();
        _paper.anchoredPosition = new Vector2(_paper.anchoredPosition.x, -60f);
        _arrival = _paper.DOAnchorPosY(0, 0.35f).SetEase(Ease.OutCubic);

        bool reading = session.Phase == PostPhase.Reading;
        _returnNotice.gameObject.SetActive(!reading);
        _body.SetActive(reading);
        _send.SetActive(reading);
        _receipt.SetActive(!reading);
        _progress.text = $"{session.Week}주차     /     {session.Number:00} - {story.letters.Length:00}";
        ShowHealth(story, session);
        if (!reading)
        {
            _address.text = $"{story.friends[session.Owner].name}     /     배달 불가";
            _returnNotice.text = session.Result;
            ShowResult(session);
            return;
        }

        _address.text = $"{session.Letter.from}    →    {session.Letter.to}";
        _verb.text = session.Body.verb;
        _hint.text = session.Letter.IsOutgoing
            ? "‘무엇을’을 가리면 다음 주 답장이 달라져요."
            : "가릴 어구를 누르세요. 한 번 더 누르면 지워져요.";
        for (int i = 0; i < _words.Length; i++)
        {
            _buttons[i].interactable = true;
            _words[i].text = session.Body.words[i];
        }
        Preview(session);
    }

    public void Preview(PostSession session)
    {
        for (int i = 0; i < _ink.Length; i++)
            _ink[i].SetActive(session.IsHidden(i));
        int cost = session.HiddenCount;
        _preview.text = $"나  {-cost}     /     " + (session.Letter.IsOutgoing
            ? (session.IsHidden(PostText.OBJECT_INDEX) ? "비밀 유지" : "비밀 공개")
            : $"{session.Letter.to}  {cost - PostText.WORD_COUNT}");
    }

    public void Receipt(PostStory story, PostSession session)
    {
        foreach (var button in _buttons) button.interactable = false;
        _send.SetActive(false);
        _receipt.SetActive(true);
        ShowHealth(story, session);
        ShowResult(session);
    }

    private void ShowHealth(PostStory story, PostSession session)
    {
        for (int i = 0; i < _meters.Length; i++)
        {
            int current = i == 0 ? session.Staff : session.Health(i - 1);
            int max = i == 0 ? PostSession.STAFF_MAX : PostSession.FRIEND_MAX;
            string label = i == 0 ? "나" : story.friends[i - 1].name;
            _health[i].text = $"{label}    {current} / {max}";
            _meters[i].rectTransform.localScale = new Vector3((float)current / max, 1, 1);
        }
    }

    private void ShowResult(PostSession session)
    {
        _result.text = session.Phase == PostPhase.Returned ? "정신력은 줄지 않아요." : session.Result;
        _next.text = session.IsLast ? "기록 보기" : "다음 편지";
    }

    public void Finish(PostStory story, PostSession session)
    {
        _desk.SetActive(false);
        _ending.SetActive(true);
        _endingTitle.text = session.Staff == 0 ? "마지막 소인" : "마지막 일요일";
        _summary.text = session.Staff == 0 ? story.gameOver : $"발송 {session.Sent.Count}통     /     반송 {session.Number - session.Sent.Count}통";
        for (int i = 0; i < _endings.Length; i++)
            _endings[i].text = $"<color=#9E4239>{story.friends[i].name}</color>     {session.Ending(i)}";
    }
}
