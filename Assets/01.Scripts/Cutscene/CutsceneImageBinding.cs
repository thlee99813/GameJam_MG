using UnityEngine;

/// <summary>컷씬 텍스트의 @image ID를 스프라이트와 연결한다.</summary>
[System.Serializable]
public class CutsceneImageBinding
{
    [SerializeField] private string _imageId;
    [SerializeField] private Sprite _sprite;

    public string ImageId => _imageId;
    public Sprite Sprite => _sprite;
}
