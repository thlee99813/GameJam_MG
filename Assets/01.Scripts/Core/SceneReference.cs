using System;
using UnityEngine;

/// <summary>
/// 인스펙터에서 씬 에셋을 드래그해 지정하고, 런타임에는 경로 문자열로 쓰는 씬 참조.
/// 씬 이름을 문자열로 적다가 오타가 나는 일을 막는다. (빌드 프로필에 씬이 등록돼 있어야 로드된다)
/// </summary>
[Serializable]
public sealed class SceneReference : ISerializationCallbackReceiver
{
    [SerializeField, HideInInspector] private string _scenePath;

#if UNITY_EDITOR
    [SerializeField] private UnityEditor.SceneAsset _sceneAsset;
#endif

    public string ScenePath => _scenePath;
    public bool IsValid => !string.IsNullOrEmpty(_scenePath);

    public void OnBeforeSerialize()
    {
#if UNITY_EDITOR
        _scenePath = _sceneAsset != null
            ? UnityEditor.AssetDatabase.GetAssetPath(_sceneAsset)
            : string.Empty;
#endif
    }

    public void OnAfterDeserialize()
    {
    }
}
