using System;
using System.Collections.Generic;

public enum PostPhase { Reading, Receipt, Returned, Finished }

/// <summary>본부나 가족이 편지를 어떻게 받아들였는지. 다음 주 답장의 글을 고른다.</summary>
public enum PostReply { Disclosed, Hidden, Misread }

public sealed class PostSession
{
    public const int STAFF_MAX = 36;
    public const int FRIEND_MAX = 16;

    private readonly PostStory _story;
    private readonly PostBalance _balance;
    private readonly Random _random;
    private readonly int[] _health;
    private readonly int[] _disclosures;
    private readonly PostReply[] _replies;
    private readonly string[] _lastNews;
    private readonly Dictionary<int, int> _sent = new();
    private PostWordBalance _words;
    private int _mask;

    public int Number { get; private set; } = 1;
    public int Week => (Number - 1) / _story.friends.Length + 1;
    public int Owner => (Number - 1) % _story.friends.Length;
    public PostLetter Letter => _story.letters[Number - 1];
    public PostText Body { get; private set; }
    public PostPhase Phase { get; private set; }
    public int Staff { get; private set; }
    public int HiddenCount { get; private set; }

    /// <summary>지금 가린 어구를 이대로 보낼 때 직원이 잃는 정신력.</summary>
    public int Cost { get; private set; }
    public string Result { get; private set; }
    public IReadOnlyDictionary<int, int> Sent => _sent;
    public bool IsLast => Staff == 0 || Number == _story.letters.Length;
    public int StaffMax => _balance.staff;
    public int FriendMax => _balance.friend;
    public int Health(int index) => _health[index];
    public bool IsHidden(int index) => (_mask & (1 << index)) != 0;

    /// <param name="balance">비우면 어구마다 1씩 잃는 기본 규칙을 쓴다.</param>
    /// <param name="seed">같은 값과 같은 선택이면 같은 결과가 나온다. 비우면 매번 다르다.</param>
    public PostSession(PostStory story, PostBalance balance = null, int? seed = null)
    {
        story.Validate();
        balance ??= PostBalance.CreateClassic(story);
        balance.Validate(story);
        _story = story;
        _balance = balance;
        _random = seed.HasValue ? new Random(seed.Value) : new Random();
        Staff = balance.staff;
        _health = new int[story.friends.Length];
        Array.Fill(_health, balance.friend);
        _disclosures = new int[_health.Length];
        _replies = new PostReply[_health.Length];
        _lastNews = new string[_health.Length];
        Open();
    }

    private void Open()
    {
        HiddenCount = 0;
        Cost = 0;
        _mask = 0;
        PostLetterBalance balance = _balance.letters[Number - 1];
        (Body, _words) = _replies[Owner] switch
        {
            PostReply.Hidden => (Letter.alternate, balance.alternate),
            PostReply.Misread => (Letter.misread, balance.misread),
            _ => ((PostText)Letter, (PostWordBalance)balance)
        };
        Phase = _health[Owner] == 0 ? PostPhase.Returned : PostPhase.Reading;
        Result = Phase == PostPhase.Returned ? _story.friends[Owner].stopped : "";
    }

    public bool Toggle(int word)
    {
        if (Phase != PostPhase.Reading || word < 0 || word >= PostText.WORD_COUNT) return false;
        _mask ^= 1 << word;
        int sign = IsHidden(word) ? 1 : -1;
        HiddenCount += sign;
        Cost += sign * _words.cost[word];
        return true;
    }

    public bool Send()
    {
        if (Phase != PostPhase.Reading) return false;

        _sent.Add(Number, _mask);
        Staff = Math.Max(0, Staff - Cost);
        Result = Body.result;
        if (Letter.IsOutgoing)
        {
            _replies[Owner] = ReadReply();
            if (_replies[Owner] == PostReply.Hidden) Result = Letter.hiddenResult;
            else if (_replies[Owner] == PostReply.Misread) Result = Letter.misreadResult;
            else _disclosures[Owner]++;
        }
        else
        {
            _health[Owner] = Math.Max(0, _health[Owner] - RollLoss());
            _replies[Owner] = PostReply.Disclosed;
            if (_health[Owner] == 0) Result += "\n" + _story.friends[Owner].stopped;
        }
        _lastNews[Owner] = Result;
        Phase = PostPhase.Receipt;
        return true;
    }

    private PostReply ReadReply()
    {
        if (IsHidden(PostText.OBJECT_INDEX)) return PostReply.Hidden;

        bool isMisread = Array.Exists(_balance.letters[Number - 1].misreadWords, IsHidden);
        return isMisread && _story.HasMisreadText(Number - 1) ? PostReply.Misread : PostReply.Disclosed;
    }

    /// <summary>남긴 어구마다 충격이 클수록 자주, 크게 다친다. 많이 가리면 불안해서 따로 다친다.</summary>
    private int RollLoss()
    {
        int loss = _balance.unease[HiddenCount];
        for (int i = 0; i < PostText.WORD_COUNT; i++)
        {
            // 가린 어구도 굴려서, 한 어구를 가려도 다른 어구의 운은 바뀌지 않게 한다.
            int impact = _words.impact[i];
            bool isHit = _random.Next(100) < _balance.chance[impact];
            int damage = _random.Next(Math.Max(1, impact)) + 1;
            if (isHit && !IsHidden(i)) loss += damage;
        }
        return loss;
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
