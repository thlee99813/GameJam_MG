using System;

// 필드명은 MagicPostBalance.json의 키와 일치해야 한다.
[Serializable]
public sealed class PostBalance
{
    public const int IMPACT_MAX = 5;

    public int staff, friend;

    /// <summary>충격 0~5인 어구를 남겼을 때 동기가 다칠 확률(%).</summary>
    public int[] chance;

    /// <summary>가린 개수 0~6에 따라 동기가 불안해서 반드시 잃는 양.</summary>
    public int[] unease;

    public PostLetterBalance[] letters;

    /// <summary>수치 파일 없이 만들 때의 규칙. 어구마다 비용 1, 가리지 않으면 반드시 1을 잃는다.</summary>
    public static PostBalance CreateClassic(PostStory story)
    {
        int[] ones = { 1, 1, 1, 1, 1, 1 };
        var same = new PostWordBalance { cost = ones, impact = ones };
        var balance = new PostBalance
        {
            staff = PostSession.STAFF_MAX,
            friend = PostSession.FRIEND_MAX,
            chance = new[] { 0, 100, 100, 100, 100, 100 },
            unease = new int[PostText.WORD_COUNT + 1],
            letters = new PostLetterBalance[story.letters.Length]
        };
        for (int i = 0; i < balance.letters.Length; i++)
        {
            balance.letters[i] = new PostLetterBalance
            {
                cost = ones, impact = ones, misreadWords = Array.Empty<int>(), alternate = same, misread = same
            };
        }
        return balance;
    }

    public void Validate(PostStory story)
    {
        if (staff <= 0 || friend <= 0)
            throw new FormatException("MagicPostBalance: staff와 friend는 1 이상이어야 합니다.");
        if (!InRange(chance, IMPACT_MAX + 1, 100))
            throw new FormatException($"MagicPostBalance: chance에는 0~100 값이 {IMPACT_MAX + 1}개 필요합니다.");
        if (!InRange(unease, PostText.WORD_COUNT + 1, int.MaxValue))
            throw new FormatException($"MagicPostBalance: unease에는 0 이상의 값이 {PostText.WORD_COUNT + 1}개 필요합니다.");
        if (letters?.Length != story.letters.Length)
            throw new FormatException($"MagicPostBalance: letters가 편지와 같은 {story.letters.Length}개여야 합니다.");

        for (int i = 0; i < letters.Length; i++)
        {
            PostLetterBalance letter = letters[i];
            bool isOutgoing = story.letters[i].IsOutgoing;
            bool isReply = i >= story.friends.Length && story.letters[i - story.friends.Length].IsOutgoing;
            bool isValid = letter != null && (isOutgoing
                ? letter.HasCost() && letter.HasMisreadWords()
                : letter.HasCost() && letter.HasImpact());
            if (isValid && isReply)
                isValid = IsComplete(letter.alternate) && IsComplete(letter.misread);

            if (!isValid)
                throw new FormatException($"MagicPostBalance: {i + 1}번 편지의 cost, impact, misreadWords를 확인하세요.");
        }
    }

    private static bool IsComplete(PostWordBalance words) => words != null && words.HasCost() && words.HasImpact();

    internal static bool InRange(int[] values, int count, int max) =>
        values?.Length == count && Array.TrueForAll(values, value => value >= 0 && value <= max);
}

/// <summary>어구 여섯 개의 가리는 비용과 숨은 충격(0~5).</summary>
[Serializable]
public class PostWordBalance
{
    public int[] cost, impact;

    public bool HasCost() => PostBalance.InRange(cost, PostText.WORD_COUNT, int.MaxValue);
    public bool HasImpact() => PostBalance.InRange(impact, PostText.WORD_COUNT, PostBalance.IMPACT_MAX);
}

[Serializable]
public sealed class PostLetterBalance : PostWordBalance
{
    /// <summary>본부와 가족에게 가는 편지에서 '무엇을'을 남기고 가리면 오해를 부르는 어구.</summary>
    public int[] misreadWords;

    public PostWordBalance alternate, misread;

    public bool HasMisreadWords() =>
        misreadWords != null && Array.TrueForAll(misreadWords, word => word >= 0 && word < PostText.OBJECT_INDEX);
}
