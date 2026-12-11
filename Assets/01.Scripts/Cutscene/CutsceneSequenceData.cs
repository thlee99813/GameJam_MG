using UnityEngine;

/// <summary>
/// 컷씬 묶음. 원본 텍스트(.txt)를 넣고 인스펙터의 Import 버튼을 누르면 Entries가 채워진다.
///
/// 텍스트 형식
///   # 프롤로그          ← 제목 (이후 이미지 없음으로 초기화)
///   @image city_night   ← 이미지 전환 (Image Bindings의 ID)
///   첫 번째 문단입니다.
///   여러 줄로 써도 한 화면에 나옵니다.
///                       ← 빈 줄 = 다음 화면 (이미지는 유지)
///   두 번째 문단입니다.
/// </summary>
[CreateAssetMenu(fileName = "Cutscene_", menuName = "Data/Cutscene/Cutscene Sequence")]
public class CutsceneSequenceData : ScriptableObject
{
    [SerializeField] private TextAsset _sourceText;
    [SerializeField] private CutsceneImageBinding[] _imageBindings;
    [SerializeField] private CutsceneEntryData[] _entries;

    public TextAsset SourceText => _sourceText;
    public CutsceneImageBinding[] ImageBindings => _imageBindings;
    public CutsceneEntryData[] Entries => _entries;

#if UNITY_EDITOR
    public void SetEntries(CutsceneEntryData[] entries)
    {
        _entries = entries;
    }
#endif
}
