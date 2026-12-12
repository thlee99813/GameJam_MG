using System;
using System.Collections.Generic;

public enum PostPhase { Reading, Receipt, Returned, Finished }

public sealed class PostSession
{
    public const int STAFF_MAX = 36;
    public const int FRIEND_MAX = 16;

    private readonly PostStory _story;
    private readonly int[] _health;
    private readonly int[] _disclosures;
    private readonly bool[] _privateReply;
    private readonly string[] _lastNews;
    private readonly Dictionary<int, int> _sent = new();
    private int _mask;

    public int Number { get; private set; } = 1;
    public int Week => (Number - 1) / _story.friends.Length + 1;
    public int Owner => (Number - 1) % _story.friends.Length;
    public PostLetter Letter => _story.letters[Number - 1];
    public PostText Body { get; private set; }
    public PostPhase Phase { get; private set; }
    public int Staff { get; private set; } = STAFF_MAX;
    public int HiddenCount { get; private set; }
    public string Result { get; private set; }
    public IReadOnlyDictionary<int, int> Sent => _sent;
    public bool IsLast => Staff == 0 || Number == _story.letters.Length;
    public int Health(int index) => _health[index];
    public bool IsHidden(int index) => (_mask & (1 << index)) != 0;

    public PostSession(PostStory story)
    {
        story.Validate();
        _story = story;
        _health = new int[story.friends.Length];
        Array.Fill(_health, FRIEND_MAX);
        _disclosures = new int[_health.Length];
        _privateReply = new bool[_health.Length];
        _lastNews = new string[_health.Length];
        Open();
    }

    private void Open()
    {
        HiddenCount = 0;
        _mask = 0;
        Body = _privateReply[Owner] ? Letter.alternate : Letter;
        Phase = _health[Owner] == 0 ? PostPhase.Returned : PostPhase.Reading;
        Result = Phase == PostPhase.Returned ? _story.friends[Owner].stopped : "";
    }

    public bool Toggle(int word)
    {
        if (Phase != PostPhase.Reading || word < 0 || word >= PostText.WORD_COUNT) return false;
        _mask ^= 1 << word;
        HiddenCount += IsHidden(word) ? 1 : -1;
        return true;
    }

    public bool Send()
    {
        if (Phase != PostPhase.Reading) return false;

        _sent.Add(Number, _mask);
        Staff = Math.Max(0, Staff - HiddenCount);
        Result = Body.result;
        _privateReply[Owner] = Letter.IsOutgoing && IsHidden(PostText.OBJECT_INDEX);
        if (Letter.IsOutgoing)
        {
            if (_privateReply[Owner]) Result = Letter.hiddenResult;
            else _disclosures[Owner]++;
        }
        else
        {
            _health[Owner] = Math.Max(0, _health[Owner] - (PostText.WORD_COUNT - HiddenCount));
            if (_health[Owner] == 0) Result += "\n" + _story.friends[Owner].stopped;
        }
        _lastNews[Owner] = Result;
        Phase = PostPhase.Receipt;
        return true;
    }

    public void Continue()
    {
        if (Phase != PostPhase.Receipt && Phase != PostPhase.Returned) return;
        if (IsLast)
        {
            Phase = PostPhase.Finished;
            return;
        }
        Number++;
        Open();
    }

    public string Ending(int index)
    {
        var friend = _story.friends[index];
        if (_health[index] == 0) return friend.lost;
        if (Staff == 0) return _lastNews[index];
        return _disclosures[index] switch
        {
            0 => friend.privateEnd,
            1 => friend.mixed,
            _ => friend.open
        };
    }
}
