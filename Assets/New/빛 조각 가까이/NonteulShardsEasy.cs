// =====================================================================
//  NonteulShardsEasy.cs — 마지막 빛 조각도 그냥 가까이 가면 바로 얻기
//
//  팀원의 NonteulShards(논틀밭틀 빛 조각)를 그대로 물려받고,
//  "꼬불꼬불 논두렁 길을 따라가야 얻는" 마지막 도전만 빼요.
//  (조각 모양·소리·빛기둥·화살표·끝 연출은 팀원 것 그대로)
//  팀원 파일은 하나도 고치지 않아요.
// =====================================================================
using System.Collections;
using UnityEngine;

public class NonteulShardsEasy : NonteulShards
{
    protected override string FinalMessage { get { return "마지막 조각이 나타났어요!\n빛기둥을 따라가서 잡아 보세요"; } }

    // 논두렁 길 도전 없음 → 마지막 조각을 바로 얻을 수 있어요
    protected override IEnumerator FinalChallenge(Shard last)
    {
        finalCollectable = true;
        yield break;
    }
    protected override void FinalUpdate(Transform cam) { }
    protected override void OnFinalCollected() { }
}
