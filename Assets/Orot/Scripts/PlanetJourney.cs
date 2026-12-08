using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 어떤 단어(행성)를 되찾았는지 기억하고, 마지막 행성우주 씬으로 넘겨주는 곳
// 단어 공간의 WordStarlight 가 별빛을 다 모으면 SetPending 으로 기억해 둠
// 첫인상 단계가 끝나는 곳에서: PlanetJourney.GoToPlanets(고른키워드들);
public static class PlanetJourney
{
    public const string SceneName = "행성우주";

    /// 이번 전시(프로그램 켜져 있는 동안) 되찾은 단어들 → 다음 관객에게도 빛나는 행성으로 남음
    public static readonly HashSet<string> Restored = new HashSet<string>();

    /// 방금 체험한 단어 → 행성우주에서 이 행성만 조각이 모이는 연출을 함
    public static string Latest;

    /// 방금 체험에서 모은 별빛 개수 → 행성우주에서 이만큼 별빛이 날아가 행성을 밝힘
    public static int LatestLights;

    /// 방금 고른 첫인상 키워드 3개
    public static string[] LatestKeywords = new string[0];

    /// 첫인상 키워드 12개 (행성 알고리즘과 같은 목록)
    public static readonly string[] Keywords =
        { "설렘", "가벼움", "생동감", "호기심", "풍성함", "아늑함", "고요함", "그리움", "정겨움", "쓸쓸함", "서늘함", "날카로움" };

    /// 단어 공간에서 별빛을 다 모았을 때 기억해 둠 (첫인상 단계로 넘겨주기용)
    public static string PendingWord;
    public static int PendingLights;
    public static void SetPending(string word, int lights) { PendingWord = word; PendingLights = lights; }

    /// 첫인상까지 끝났을 때 이것만 부르면 됨 → 방금 체험한 단어 행성이 밝혀지는 행성우주로
    ///     PlanetJourney.GoToPlanets(고른키워드들);   // 키워드는 없어도 됨
    public static void GoToPlanets(string[] keywords = null) => FinishWord(PendingWord, PendingLights, keywords);

    /// 단어·별빛·키워드를 한 번에 넘기며 행성우주로
    public static void FinishWord(string word, int lights = 7, string[] keywords = null)
    {
        if (!string.IsNullOrEmpty(word)) { Restored.Add(word); Latest = word; }
        LatestLights = Mathf.Max(1, lights);
        LatestKeywords = keywords ?? new string[0];
        if (keywords != null) Debug.Log($"[별말씀] {word} 첫인상: {string.Join(", ", keywords)} / 별빛 {LatestLights}개");
        SceneManager.LoadScene(SceneName);
    }

    public static bool IsRestored(IEnumerable<string> words)
    {
        foreach (var w in words) if (Restored.Contains(w)) return true;
        return false;
    }

    public static bool IsLatest(IEnumerable<string> words)
    {
        if (string.IsNullOrEmpty(Latest)) return false;
        foreach (var w in words) if (w == Latest) return true;
        return false;
    }

    /// 다음 단계로 넘어가면 '방금 되찾음' 표시만 지움 (행성은 계속 빛남)
    public static void ClearLatest() => Latest = null;

    /// 전시 처음 상태로 (모든 행성 다시 깨진 상태)
    public static void ResetAll() { Restored.Clear(); Latest = null; }
}
