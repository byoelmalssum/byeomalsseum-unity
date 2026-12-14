using Byeolmalsseum;
using UnityEngine;

// [퍼르퍼르] 걷기 시점
//   팀 공용 체험 카메라(ExperienceCamera)는 고치지 않고, 이 씬에서만 덧붙여서 바꿔요.
//   · 마우스  : 둘러보기만 (위를 봐도 날지 않고, 아래를 봐도 내려앉지 않음)
//   · 방향키  : 땅 위를 걷기 (보는 방향 기준 앞·뒤·옆, 높이는 늘 눈높이)
//   · Space   : 누르고 있으면 위로 날아오르고, 떼면 천천히 내려와 땅에 내려앉음
//   · 눈높이  : Eye Height 로 조절 (시작 위치 높이도 같이 맞춰 줌)
[DefaultExecutionOrder(1000)]   // 팀원 카메라가 시선을 돌린 다음에 위치를 맞춤
public class PeureuWalk : MonoBehaviour
{
    [Header("눈높이")]
    [Tooltip("땅에서 눈까지 높이 (m). 클수록 시점이 높아져요")] public float eyeHeight = 2.2f;
    [Tooltip("켜면 시작 위치(글자가 나타나는 곳)도 이 눈높이에 맞춰요")] public bool applyToStartPoint = true;

    [Header("걷기 (방향키)")]
    [Tooltip("걷는 속도 (m/초)")] public float walkSpeed = 3f;
    [Tooltip("클수록 출발·멈춤이 빠릿해요")] public float acceleration = 8f;
    [Tooltip("켜면 W A S D 로도 걸을 수 있어요")] public bool allowWASD = false;

    [Header("날기 (Space 누르고 있기)")]
    public bool allowFly = true;
    [Tooltip("올라가는 속도 (m/초)")] public float riseSpeed = 3f;
    [Tooltip("Space를 떼면 내려오는 속도 (m/초)")] public float fallSpeed = 2.5f;
    [Tooltip("땅에서 최대 몇 m까지 날 수 있는지")] public float maxFlyHeight = 8f;
    [Tooltip("올라가기·내려오기로 바뀔 때 부드러움 (클수록 빠릿)")] public float flySmooth = 4f;

    [Header("땅")]
    [Tooltip("비워 두면 씬에서 자동으로 찾아요")] public PeureuGround ground;
    [Tooltip("언덕을 따라 높이가 바뀌는 부드러움 (클수록 빠릿)")] public float groundFollow = 10f;

    ExperienceCamera ec;
    Vector3 velocity;          // 걷는 속도 (가로만)
    float fly, flyVel;         // 땅에서 날아오른 높이, 위아래 속도
    float smoothGround;
    bool groundReady;
    float fallbackGround;      // 땅을 못 찾았을 때 쓸 바닥 높이

    void Awake()
    {
        ec = FindAnyObjectByType<ExperienceCamera>();
        if (ec == null) { Debug.LogWarning("[퍼르퍼르 걷기] 체험 카메라를 못 찾았어요."); enabled = false; return; }
        if (ground == null) ground = FindAnyObjectByType<PeureuGround>();

        ec.allowVertical = false;   // Space·Ctrl 로 위아래 날기 끄기
        ec.moveSpeed = 0f;          // 이동은 이 스크립트가 직접 (시선은 팀원 카메라 그대로)

        Transform sp = ec.startPoint ? ec.startPoint : ec.transform;
        fallbackGround = sp.position.y - 1.6f;

        if (applyToStartPoint && ec.startPoint)
        {
            Vector3 p = ec.startPoint.position;
            p.y = GroundY(p) + eyeHeight;
            ec.startPoint.position = p;
        }
    }

    float GroundY(Vector3 world)
    {
        if (ground == null) return fallbackGround;
        Vector3 l = ground.transform.InverseTransformPoint(world);
        l.y = ground.Height(l.x, l.z);
        return ground.transform.TransformPoint(l).y;
    }

    void LateUpdate()
    {
        if (ec == null || !ec.enabled || !ec.Cam.enabled) return;
        if (!ec.MovementEnabled || ec.Paused)
        {
            // 글자·연출 중이거나 ESC 메뉴: 위치는 건드리지 않고 멈춤
            velocity = Vector3.zero;
            groundReady = false;
            return;
        }

        float dt = Time.deltaTime;
        Transform t = ec.transform;

        // ── 걷기: 보는 방향을 땅에 눕혀서 (위·아래를 봐도 앞으로만 감)
        Vector3 fwd = t.forward; fwd.y = 0;
        Vector3 right = t.right; right.y = 0;
        fwd = fwd.sqrMagnitude > 1e-6f ? fwd.normalized : Vector3.forward;
        right = right.sqrMagnitude > 1e-6f ? right.normalized : Vector3.right;

        Vector3 input = Vector3.zero;
        if (BmInput.Held(BmKey.Up) || (allowWASD && BmInput.Held(BmKey.W))) input += fwd;
        if (BmInput.Held(BmKey.Down) || (allowWASD && BmInput.Held(BmKey.S))) input -= fwd;
        if (BmInput.Held(BmKey.Right) || (allowWASD && BmInput.Held(BmKey.D))) input += right;
        if (BmInput.Held(BmKey.Left) || (allowWASD && BmInput.Held(BmKey.A))) input -= right;

        Vector3 target = input.sqrMagnitude > 0 ? input.normalized * walkSpeed : Vector3.zero;
        velocity = Vector3.Lerp(velocity, target, 1f - Mathf.Exp(-acceleration * dt));

        Vector3 p = t.position + velocity * dt;

        // 다닐 수 있는 범위 (팀 도구가 정한 범위, 가로만)
        if (ec.Limit.HasValue)
        {
            Bounds b = ec.Limit.Value;
            float x = Mathf.Clamp(p.x, b.min.x, b.max.x), z = Mathf.Clamp(p.z, b.min.z, b.max.z);
            if (x != p.x) velocity.x = 0;
            if (z != p.z) velocity.z = 0;
            p.x = x; p.z = z;
        }

        // ── 날기: Space 누르는 동안 올라가고, 떼면 천천히 내려앉음
        bool holding = allowFly && BmInput.Held(BmKey.Space);
        float wantVel = holding ? riseSpeed : -fallSpeed;
        flyVel = Mathf.Lerp(flyVel, wantVel, 1f - Mathf.Exp(-flySmooth * dt));
        fly += flyVel * dt;
        if (fly <= 0f) { fly = 0f; if (flyVel < 0f) flyVel = 0f; }
        if (fly >= maxFlyHeight) { fly = maxFlyHeight; if (flyVel > 0f) flyVel = 0f; }

        // ── 높이: 땅 + 눈높이 + 뛴 높이
        float g = GroundY(p);
        if (!groundReady) { smoothGround = g; groundReady = true; }
        smoothGround = Mathf.Lerp(smoothGround, g, 1f - Mathf.Exp(-groundFollow * dt));
        p.y = smoothGround + eyeHeight + fly;

        t.position = p;
    }
}
