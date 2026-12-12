using UnityEngine;

public sealed class PostDeskController : MonoBehaviour
{
    [SerializeField] private TextAsset _storyFile;
    [SerializeField] private PostDeskView _view;
    [SerializeField] private AudioCue _music;
    [SerializeField] private AudioCue _envelope;
    [SerializeField] private AudioCue _pen;
    [SerializeField] private AudioCue _stamp;

    private PostStory _story;
    private PostSession _session;

    private void Start()
    {
        if (!_storyFile || !_view || !_music || !_envelope || !_pen || !_stamp || !AudioManager.Instance)
        {
            Debug.LogError($"{name}: _storyFile, _view, _music, _envelope, _pen, _stamp 및 AudioManager 연결을 확인하세요.", this);
            enabled = false;
            return;
        }
        _story = JsonUtility.FromJson<PostStory>(_storyFile.text);
        AudioManager.Instance.PlayBgm(_music);
    }

    public void Begin()
    {
        _session = new PostSession(_story);
        OpenLetter();
    }

    private void OpenLetter()
    {
        AudioManager.Instance.PlaySfx(_envelope);
        _view.Open(_story, _session);
    }

    public void Toggle(int word)
    {
        if (!_session.Toggle(word)) return;
        AudioManager.Instance.PlaySfx(_pen);
        _view.Preview(_session);
    }

    public void Send()
    {
        if (!_session.Send()) return;
        AudioManager.Instance.PlaySfx(_stamp);
        _view.Receipt(_story, _session);
    }

    public void Continue()
    {
        _session.Continue();
        if (_session.Phase == PostPhase.Finished) _view.Finish(_story, _session);
        else OpenLetter();
    }
}
