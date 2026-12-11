public enum DialogueAdvanceMode
{
    Manual,   // Submit/클릭으로 넘김
    Auto,     // 타이핑이 끝나고 일정 시간 뒤 자동으로 넘김 (Submit으로도 넘길 수 있음)
    External  // 코드에서 Advance()를 호출할 때만 넘김 (튜토리얼 등)
}
