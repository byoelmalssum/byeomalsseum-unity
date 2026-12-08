using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 메뉴 Tools > 별말씀 > 행성우주 씬 만들기 · 열기
// 마지막 장면: 단어 공간에서 모아 온 별빛이 날아와, 빛을 잃은 행성을 다시 밝힘
// 행성 자리에는 일단 색 공(임시)이 들어감 → 나중에 팀원 행성 모델로 바꾸면 됨
public static class PlanetSceneSetup
{
    const string ScenePath = "Assets/Orot/행성우주.unity";
    const string MatDir = "Assets/Orot/Planet/임시재질";

    struct PlanetDef { public string name; public string hex; public Vector3 pos; public string[] words; }

    static readonly PlanetDef[] Planets =
    {
        new PlanetDef { name = "퍼르퍼르",   hex = "#F59AB8", pos = new Vector3(-6f,  1.5f, 12f), words = new[] { "퍼르퍼르", "하늑하늑" } },
        new PlanetDef { name = "길차다",     hex = "#7FCB8C", pos = new Vector3(-2f, -1.5f, 10f), words = new[] { "길차다", "우북하다" } },
        new PlanetDef { name = "논틀밭틀",   hex = "#F2B266", pos = new Vector3( 2f,  1.5f, 11f), words = new[] { "논틀밭틀", "고샅" } },
        new PlanetDef { name = "살천스럽다", hex = "#7EB6EE", pos = new Vector3( 6f, -1f,   12f), words = new[] { "살천스럽다", "맵짜다" } },
    };

    [MenuItem("Tools/별말씀/행성우주 씬 만들기 · 열기", priority = 203)]
    static void CreateOrOpen()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (File.Exists(ScenePath))
        {
            EditorSceneManager.OpenScene(ScenePath);
            Register();
            return;
        }

        EnsureFolder("Assets/Orot/Planet");
        EnsureFolder(MatDir);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ── 카메라: 짙은 남색 우주, 빛 번짐 켜기
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.02f, .03f, .08f);
        cam.fieldOfView = 55; cam.nearClipPlane = .1f; cam.farClipPlane = 300;
        cam.allowHDR = true;
        camGo.AddComponent<AudioListener>();
        var camData = cam.GetUniversalAdditionalCameraData();
        camData.renderPostProcessing = true;
        camGo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        // ── 빛: 은은한 달빛
        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(.85f, .88f, 1f);
        light.intensity = .9f;
        lightGo.transform.rotation = Quaternion.Euler(35, -30, 0);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.12f, .13f, .2f);

        // ── 빛 번짐 (Bloom)
        var volGo = new GameObject("빛 번짐 (Global Volume)");
        var vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = BloomProfile();

        // ── 배경 별가루
        StarDust();

        // ── 행성 (임시 색 공)
        var root = new GameObject("행성들").transform;
        foreach (var p in Planets)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "행성 " + p.name + " (임시 공 - 나중에 모델로 교체)";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(root, false);
            go.transform.position = p.pos;
            go.transform.localScale = Vector3.one * 2.5f;
            go.GetComponent<MeshRenderer>().sharedMaterial = PlanetMat(p.name, p.hex);
            var re = go.AddComponent<PlanetLight>();
            re.words = p.words;
            re.previewAsLatest = p.name == "길차다";   // 씬만 바로 플레이할 때 미리보기용
        }

        // ── 전체 연출 (가까이 → 불 켜짐 → 뒤로 빠짐 → 고르기)
        new GameObject("행성우주 연출").AddComponent<PlanetFinale>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        Register();
        Debug.Log("[별말씀] 행성우주 씬을 만들었어요. 바로 플레이하면 길차다가 되찾은 행성으로 미리보기 돼요.");
    }

    // Build Profiles 씬 목록에 추가 (없을 때만)
    static void Register()
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (list.Exists(s => s.path == ScenePath)) return;
        list.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    static VolumeProfile BloomProfile()
    {
        string path = "Assets/Orot/행성우주_빛번짐.asset";
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (prof) return prof;
        prof = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(prof, path);
        var bloom = prof.Add<Bloom>(true);
        bloom.threshold.Override(.9f); bloom.intensity.Override(1.2f); bloom.scatter.Override(.7f);
        AssetDatabase.AddObjectToAsset(bloom, prof);
        var tone = prof.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.Neutral);
        AssetDatabase.AddObjectToAsset(tone, prof);
        var vig = prof.Add<Vignette>(true);
        vig.intensity.Override(.25f); vig.smoothness.Override(.5f);
        AssetDatabase.AddObjectToAsset(vig, prof);
        EditorUtility.SetDirty(prof);
        AssetDatabase.SaveAssets();
        return prof;
    }

    static Material PlanetMat(string name, string hex)
    {
        string path = $"{MatDir}/임시 {name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        m = new Material(tmp.GetComponent<Renderer>().sharedMaterial);
        Object.DestroyImmediate(tmp);
        ColorUtility.TryParseHtmlString(hex, out var c);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .35f);
        if (m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");                    // 은은하게 스스로 빛남 → 다 모였을 때 번쩍
            m.SetColor("_EmissionColor", c * .35f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void StarDust()
    {
        var go = new GameObject("배경 별가루");
        go.transform.position = new Vector3(0, 0, 20);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.prewarm = true;
        main.startLifetime = 1000f; main.startSpeed = 0;
        main.startSize = new ParticleSystem.MinMaxCurve(.04f, .14f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .95f, .85f), new Color(.7f, .8f, 1f));
        main.maxParticles = 700;
        var em = ps.emission; em.rateOverTime = 0;
        em.SetBursts(new[] { new ParticleSystem.Burst(0, 700) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(90, 50, 40);

        string path = $"{MatDir}/별가루.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shd = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shd)
            {
                mat = new Material(shd);
                var tex = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
                if (tex && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                mat.SetFloat("_Surface", 1); mat.SetFloat("_Blend", 2);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                mat.SetFloat("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
                AssetDatabase.CreateAsset(mat, path);
            }
        }
        if (mat) go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
