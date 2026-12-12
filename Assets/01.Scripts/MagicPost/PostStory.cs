using System;

// 필드명은 MagicPost.json의 키와 일치해야 한다.
[Serializable]
public sealed class PostStory
{
    public Correspondent[] friends;
    public PostLetter[] letters;
    public string gameOver;

    public void Validate()
    {
        if (friends == null || friends.Length != 3 || letters == null ||
            letters.Length == 0 || letters.Length % friends.Length != 0 || string.IsNullOrWhiteSpace(gameOver))
            throw new FormatException("MagicPost: 동기 세 명과 매주 세 통, 게임오버 문구가 필요합니다.");

        for (int i = 0; i < friends.Length; i++)
        {
            var friend = friends[i];
            if (friend == null || Missing(friend.name, friend.stopped, friend.lost, friend.open, friend.mixed, friend.privateEnd))
                throw new FormatException($"MagicPost: {i + 1}번째 동기 정보가 부족합니다.");
        }

        for (int i = 0; i < letters.Length; i++)
        {
            var letter = letters[i];
            string owner = friends[i % friends.Length].name;
            if (letter == null || Missing(letter.from, letter.to) || !ValidText(letter) ||
                (letter.IsOutgoing ? letter.from != owner : letter.to != owner))
                throw new FormatException($"MagicPost: {i + 1}번 발신인, 수신인, 본문을 확인하세요.");

            if (!letter.IsOutgoing) continue;
            int reply = i + friends.Length;
            if (Missing(letter.hiddenResult) || reply >= letters.Length || letters[reply] == null ||
                letters[reply].from != letter.to || letters[reply].to != owner || !ValidText(letters[reply].alternate))
                throw new FormatException($"MagicPost: {i + 1}번 비공개 결과와 다음 주 답장이 필요합니다.");
        }
    }

    /// <summary>본부나 가족에게 가는 편지에 오해했을 때의 결과와 다음 주 답장이 모두 있는지.</summary>
    public bool HasMisreadText(int index)
    {
        int reply = index + friends.Length;
        return reply < letters.Length && !Missing(letters[index].misreadResult) && ValidText(letters[reply].misread);
    }

    private static bool ValidText(PostText text) =>
        text != null && !Missing(text.verb, text.result) && text.words?.Length == PostText.WORD_COUNT && !Missing(text.words);

    private static bool Missing(params string[] values) => Array.Exists(values, string.IsNullOrWhiteSpace);
}

[Serializable]
public sealed class Correspondent
{
    public string name, stopped, lost, open, mixed, privateEnd;
}

[Serializable]
public class PostText
{
    public const int WORD_COUNT = 6;
    public const int OBJECT_INDEX = 5;

    public string[] words;
    public string verb, result;
}

[Serializable]
public sealed class PostLetter : PostText
{
    public string from, to, hiddenResult, misreadResult;
    public PostText alternate, misread;
    public bool IsOutgoing => to == "본부" || to == "가족";
}
