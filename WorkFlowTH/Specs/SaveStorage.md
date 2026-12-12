# 저장

> 코드 기준, 미검증

## 목적

설정·진행 데이터를 JSON 파일로 저장하고 파일이 깨져도 직전 상태로 복구한다.

## 진입점

- `Assets/01.Scripts/Core/JsonStorage.cs` (정적 클래스, 씬 배치 불필요)
  - `Save(상대 경로, 데이터)`
  - `TryLoad(상대 경로, out 데이터)`: 성공 여부를 반환
  - `LoadOrDefault<T>(상대 경로)`: 실패하면 `new T()`
  - `Exists(상대 경로)` · `Delete(상대 경로)`

## 동작

- `Application.persistentDataPath` 아래에 저장하며 하위 폴더는 자동으로 만든다.
- 임시 파일에 쓴 뒤 교체하고 직전 파일을 `.bak`으로 남긴다.
- 본 파일이 없거나 읽지 못하면 `.bak`에서 불러온다.
- 쓰기 실패(용량·권한)는 예외가 그대로 호출한 쪽으로 올라간다.

## 제약

- `JsonUtility`를 쓰므로 `[Serializable]` 클래스의 public 또는 `[SerializeField]` 필드만 저장된다. Dictionary와 프로퍼티는 저장되지 않는다.

## 의존

- 현재 쓰는 곳이 없다. 오디오 볼륨은 이 시스템이 아니라 PlayerPrefs에 저장한다([오디오](Audio.md)).

## 미정

- 저장할 데이터, 슬롯 수, 저장 시점, 버전이 바뀐 파일의 처리
