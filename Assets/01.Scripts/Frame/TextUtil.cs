using System;
using System.Text;

public static class TextUtil
{
    private enum FinalConsonant
    {
        None,   // 받침 없음
        Rieul,  // ㄹ 받침
        Other,  // ㄹ 외 받침
    }

    private const string RO_MARKER = "으로/로";

    // 마커, 받침 있을 때, 받침 없을 때
    private static readonly (string Marker, string WithFinal, string WithoutFinal)[] _koreanParticles =
    {
        ("을/를", "을", "를"),
        ("이/가", "이", "가"),
        ("은/는", "은", "는"),
        ("과/와", "과", "와"),
        (RO_MARKER, "으로", "로"), // ㄹ 받침은 받침 없음과 같이 "로"
    };

    /// <summary>
    /// 조사 마커를 앞 글자의 받침에 맞게 바꾼다.
    /// "사과을/를" → "사과를", "3이/가" → "3이", "서울으로/로" → "서울로", "&lt;b&gt;칼&lt;/b&gt;을/를" → "&lt;b&gt;칼&lt;/b&gt;을"
    /// </summary>
    public static string ApplyKoreanParticles(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;

        foreach (var particle in _koreanParticles)
        {
            int markerIndex = text.IndexOf(particle.Marker, StringComparison.Ordinal);
            if (markerIndex < 0) continue;

            var sb = new StringBuilder(text.Length);
            int cursor = 0;

            while (markerIndex >= 0)
            {
                sb.Append(text, cursor, markerIndex - cursor);

                FinalConsonant final = GetFinalConsonant(text, markerIndex - 1);
                bool useWithFinal = particle.Marker == RO_MARKER
                    ? final == FinalConsonant.Other
                    : final != FinalConsonant.None;

                sb.Append(useWithFinal ? particle.WithFinal : particle.WithoutFinal);

                cursor = markerIndex + particle.Marker.Length;
                markerIndex = text.IndexOf(particle.Marker, cursor, StringComparison.Ordinal);
            }

            sb.Append(text, cursor, text.Length - cursor);
            text = sb.ToString();
        }

        return text;
    }

    private static FinalConsonant GetFinalConsonant(string text, int index)
    {
        // 리치 텍스트 태그와 닫는 괄호/따옴표는 건너뛰고 그 앞 글자를 기준으로 한다.
        while (index >= 0)
        {
            char c = text[index];
            if (c == '>')
            {
                int tagStart = text.LastIndexOf('<', index);
                if (tagStart < 0) break;
                index = tagStart - 1;
            }
            else if (IsClosingPunctuation(c))
            {
                index--;
            }
            else
            {
                break;
            }
        }

        if (index < 0) return FinalConsonant.None;

        char ch = text[index];

        // 한글 음절
        if (ch >= 0xAC00 && ch <= 0xD7A3)
        {
            int jong = (ch - 0xAC00) % 28;
            if (jong == 0) return FinalConsonant.None;
            return jong == 8 ? FinalConsonant.Rieul : FinalConsonant.Other;
        }

        // 숫자: 영(0)·십·백·천·만 모두 받침, 일·칠·팔은 ㄹ 받침, 삼·육은 받침
        switch (ch)
        {
            case '1': case '7': case '8': return FinalConsonant.Rieul;
            case '0': case '3': case '6': return FinalConsonant.Other;
            case '2': case '4': case '5': case '9': return FinalConsonant.None;
        }

        // 영문: 마지막 글자로 근사 (l → ㄹ, m·n(ng) → 받침, 나머지는 받침 없음)
        switch (char.ToLowerInvariant(ch))
        {
            case 'l': return FinalConsonant.Rieul;
            case 'm': case 'n': return FinalConsonant.Other;
        }

        return FinalConsonant.None;
    }

    private static bool IsClosingPunctuation(char c)
    {
        switch (c)
        {
            case ')': case ']': case '}': case '"': case '\'':
            case '”': case '’': case '」': case '』': case '》': case '〉':
                return true;
            default:
                return false;
        }
    }
}
