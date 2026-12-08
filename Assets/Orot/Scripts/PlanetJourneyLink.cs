using UnityEngine;

// 첫인상 씬 ↔ 행성우주 연결용
// 첫인상 씬의 '완료' 버튼 On Click() 에 이 컴포넌트의 Go() 를 연결하면
// 방금 체험한 단어 행성이 밝혀지는 행성우주 씬으로 넘어감
public class PlanetJourneyLink : MonoBehaviour
{
    /// 방금 체험한 단어 (첫인상 화면 제목 등에 쓰고 싶으면 읽어 가기)
    public static string CurrentWord => PlanetJourney.PendingWord;

    /// 버튼에 연결: 키워드 없이 행성우주로
    public void Go() => PlanetJourney.GoToPlanets();

    /// 코드에서: 고른 키워드까지 넘기며 행성우주로
    public static void Go(string[] keywords) => PlanetJourney.GoToPlanets(keywords);
}
