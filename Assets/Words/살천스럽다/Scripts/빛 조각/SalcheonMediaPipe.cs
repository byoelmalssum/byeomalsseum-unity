using System;
using System.Runtime.InteropServices;

// [살천스럽다] MediaPipe 몸 인식 — Unity 안에서 바로 (파이썬 없이)
//  Plugins/x86_64/libmediapipe.dll (MediaPipe 공식 배포본에 든 것) 을 직접 부름
//  · 몸 인식 모델: Resources/살천 몸 인식/pose_landmarker_lite.bytes
//  · Windows 64비트 전용
public sealed class SalcheonMediaPipe : IDisposable
{
    const string Lib = "libmediapipe";

    [StructLayout(LayoutKind.Sequential)]
    struct BaseOptions
    {
        public IntPtr model_asset_buffer;
        public uint model_asset_buffer_count;
        public IntPtr model_asset_path;
        public int file_descriptor;
        public int @delegate;
        public int host_environment;
        public int host_system;
        public IntPtr host_version;
        public IntPtr ca_bundle_path;
        public IntPtr app_id;
        public IntPtr app_version;
        public IntPtr npu_dispatch_library_dir;
        public int cpu_num_threads;
        [MarshalAs(UnmanagedType.U1)] public bool cpu_use_xnnpack;
        public IntPtr gpu_cached_kernel_path;
        public IntPtr gpu_serialized_model_dir;
        public IntPtr gpu_model_token;
        public int gpu_backend;
        public UIntPtr litert_runtime_handle;
        public UIntPtr litert_gpu_accelerator_handle;
        public IntPtr litert_runtime_context;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct PoseOptions
    {
        public BaseOptions base_options;
        public int running_mode;
        public int num_poses;
        public float min_pose_detection_confidence;
        public float min_pose_presence_confidence;
        public float min_tracking_confidence;
        [MarshalAs(UnmanagedType.U1)] public bool output_segmentation_masks;
        public IntPtr result_callback;
        public IntPtr result_callback_user_data;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct PoseResult
    {
        public IntPtr segmentation_masks;
        public uint segmentation_masks_count;
        public IntPtr pose_landmarks;          // MpNormalizedLandmarks[]
        public uint pose_landmarks_count;
        public IntPtr pose_world_landmarks;
        public uint pose_world_landmarks_count;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Landmarks { public IntPtr landmarks; public uint landmarks_count; }

    [StructLayout(LayoutKind.Sequential)]
    struct Landmark
    {
        public float x, y, z;
        [MarshalAs(UnmanagedType.U1)] public bool has_visibility;
        public float visibility;
        [MarshalAs(UnmanagedType.U1)] public bool has_presence;
        public float presence;
        public IntPtr name;
    }

    [DllImport(Lib)] static extern int MpPoseLandmarkerCreate(ref PoseOptions options, out IntPtr landmarker, out IntPtr error);
    [DllImport(Lib)] static extern int MpPoseLandmarkerDetectForVideo(IntPtr landmarker, IntPtr image, IntPtr processingOptions, long timestampMs, out PoseResult result, out IntPtr error);
    [DllImport(Lib)] static extern void MpPoseLandmarkerCloseResult(ref PoseResult result);
    [DllImport(Lib)] static extern int MpPoseLandmarkerClose(IntPtr landmarker, out IntPtr error);
    [DllImport(Lib)] static extern int MpImageCreateFromUint8Data(int format, int width, int height, IntPtr data, int size, out IntPtr image, out IntPtr error);
    [DllImport(Lib)] static extern void MpImageFree(IntPtr image);
    [DllImport(Lib)] static extern void MpErrorFree(IntPtr error);

    const int FORMAT_SRGB = 1;
    const int RUNNING_MODE_VIDEO = 2;

    IntPtr handle;
    GCHandle modelPin;
    static readonly int LandmarkSize = Marshal.SizeOf(typeof(Landmark));
    static readonly int LandmarksSize = Marshal.SizeOf(typeof(Landmarks));

    public SalcheonMediaPipe(byte[] model)
    {
        modelPin = GCHandle.Alloc(model, GCHandleType.Pinned);
        var o = new PoseOptions();
        o.base_options.model_asset_buffer = modelPin.AddrOfPinnedObject();
        o.base_options.model_asset_buffer_count = (uint)model.Length;
        o.base_options.file_descriptor = -1;
        o.base_options.@delegate = 1;   // CPU
        o.base_options.host_system = 3; // Windows
        o.running_mode = RUNNING_MODE_VIDEO;
        o.num_poses = 1;
        o.min_pose_detection_confidence = 0.5f;
        o.min_pose_presence_confidence = 0.5f;
        o.min_tracking_confidence = 0.5f;
        IntPtr err;
        Check(MpPoseLandmarkerCreate(ref o, out handle, out err), err, "몸 인식기 만들기");
    }

    /// rgb: 위쪽 줄부터 RGB 3바이트씩. 몸을 찾으면 33개 점(x, y = 0~1 화면 비율, 왼쪽 위 기준, 보임 정도) 을 채우고 true
    public bool Detect(byte[] rgb, int width, int height, long timestampMs, float[] xs, float[] ys, float[] vis)
    {
        if (handle == IntPtr.Zero) return false;
        var pin = GCHandle.Alloc(rgb, GCHandleType.Pinned);
        IntPtr image = IntPtr.Zero, err;
        try
        {
            Check(MpImageCreateFromUint8Data(FORMAT_SRGB, width, height, pin.AddrOfPinnedObject(), width * height * 3, out image, out err), err, "이미지 넘기기");
            PoseResult r;
            Check(MpPoseLandmarkerDetectForVideo(handle, image, IntPtr.Zero, timestampMs, out r, out err), err, "몸 찾기");
            try
            {
                if (r.pose_landmarks_count == 0 || r.pose_landmarks == IntPtr.Zero) return false;
                var set = (Landmarks)Marshal.PtrToStructure(r.pose_landmarks, typeof(Landmarks));
                int n = Math.Min((int)set.landmarks_count, xs.Length);
                for (int i = 0; i < n; i++)
                {
                    var p = (Landmark)Marshal.PtrToStructure(new IntPtr(set.landmarks.ToInt64() + (long)i * LandmarkSize), typeof(Landmark));
                    xs[i] = p.x; ys[i] = p.y; vis[i] = p.has_visibility ? p.visibility : 1f;
                }
                return n >= 17;
            }
            finally { MpPoseLandmarkerCloseResult(ref r); }
        }
        finally
        {
            if (image != IntPtr.Zero) MpImageFree(image);
            pin.Free();
        }
    }

    static void Check(int status, IntPtr err, string what)
    {
        if (status == 0) return;
        string msg = err != IntPtr.Zero ? Marshal.PtrToStringAnsi(err) : "";
        if (err != IntPtr.Zero) MpErrorFree(err);
        throw new Exception(what + " 실패 (" + status + "): " + msg);
    }

    public void Dispose()
    {
        if (handle != IntPtr.Zero) { IntPtr err; MpPoseLandmarkerClose(handle, out err); if (err != IntPtr.Zero) MpErrorFree(err); handle = IntPtr.Zero; }
        if (modelPin.IsAllocated) modelPin.Free();
    }
}
