# 살천스럽다 — 눈보라 헤치기 (MediaPipe 몸 인식 → Unity로 보내기)
#
#  실행: 같은 폴더의 '실행.bat' 더블클릭 (처음 한 번은 설치 때문에 오래 걸림)
#  끄기: 카메라 창에서 q
#  다른 카메라 쓰기: python salcheon_pose.py 1   (숫자 = 카메라 번호)
#
#  알아내는 동작
#   · 헤치기: 두 팔을 앞으로 모았다가 → 옆으로 활짝 벌리면 1번
#   · 막기:   두 손을 얼굴 앞으로 (팔로 얼굴 가리기)
#  Unity(127.0.0.1:5065)로 1초에 약 30번 {"seen","guard","strokes","spread"} 를 보냄

import json, math, os, socket, sys, time, urllib.request

import cv2
import mediapipe as mp

HOST, PORT = "127.0.0.1", 5065
CAM = int(sys.argv[1]) if len(sys.argv) > 1 else 0
HERE = os.path.dirname(os.path.abspath(__file__))

CLOSE_SPREAD = 1.1   # 두 손목 사이가 어깨너비의 이 배보다 좁으면 '모음'
OPEN_SPREAD = 2.1    # 이 배보다 넓으면 '벌림' → 헤치기 1번


def make_detector():
    """예전 방식(mp.solutions)이 있으면 그걸, 없으면 새 방식(Tasks)으로."""
    try:
        pose = mp.solutions.pose.Pose(model_complexity=1, min_detection_confidence=0.5, min_tracking_confidence=0.5)

        def detect(rgb, ts):
            r = pose.process(rgb)
            if not r.pose_landmarks:
                return None
            return [(p.x, p.y, p.visibility) for p in r.pose_landmarks.landmark]

        return detect
    except AttributeError:
        from mediapipe.tasks import python as mpt
        from mediapipe.tasks.python import vision

        model = os.path.join(HERE, "pose_landmarker_lite.task")
        if not os.path.exists(model):
            print("몸 인식 모델 내려받는 중… (처음 한 번)")
            urllib.request.urlretrieve(
                "https://storage.googleapis.com/mediapipe-models/pose_landmarker/pose_landmarker_lite/float16/latest/pose_landmarker_lite.task",
                model)
        with open(model, "rb") as f:  # 경로에 한글이 있으면 MediaPipe가 못 열어서, 내용을 직접 읽어 넘김
            model_bytes = f.read()
        opts = vision.PoseLandmarkerOptions(
            base_options=mpt.BaseOptions(model_asset_buffer=model_bytes),
            running_mode=vision.RunningMode.VIDEO, num_poses=1)
        lm = vision.PoseLandmarker.create_from_options(opts)

        def detect(rgb, ts):
            r = lm.detect_for_video(mp.Image(image_format=mp.ImageFormat.SRGB, data=rgb), ts)
            if not r.pose_landmarks:
                return None
            return [(p.x, p.y, p.visibility if p.visibility is not None else 1.0) for p in r.pose_landmarks[0]]

        return detect


def main():
    detect = make_detector()
    cap = cv2.VideoCapture(CAM, cv2.CAP_DSHOW) if os.name == "nt" else cv2.VideoCapture(CAM)
    if not cap.isOpened():
        print(f"카메라 {CAM}번을 열 수 없어요. 다른 번호로: python salcheon_pose.py 1")
        input("엔터를 누르면 닫혀요")
        return
    sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    print(f"Unity로 보내는 중 ({HOST}:{PORT}) — 카메라 창에서 q 누르면 끝")

    strokes, closed, t0 = 0, False, time.time()
    flash = 0.0
    while True:
        ok, frame = cap.read()
        if not ok:
            time.sleep(0.05)
            continue
        frame = cv2.flip(frame, 1)  # 거울처럼
        h, w = frame.shape[:2]
        L = detect(cv2.cvtColor(frame, cv2.COLOR_BGR2RGB), int((time.time() - t0) * 1000))

        seen, guard, spread = 0, 0, 0.0
        if L:
            nose, ls, rs, lw, rw = L[0], L[11], L[12], L[15], L[16]
            if ls[2] > 0.5 and rs[2] > 0.5:
                seen = 1
                sw = max(1e-3, math.dist(ls[:2], rs[:2]))         # 어깨너비
                sy = (ls[1] + rs[1]) / 2                           # 어깨 높이
                spread = abs(lw[0] - rw[0]) / sw
                near_face = lambda p: math.dist(p[:2], nose[:2]) < 0.95 * sw
                raised = lambda p: p[1] < sy + 0.1 * sw
                guard = int((near_face(lw) and near_face(rw)) or (raised(lw) and raised(rw) and spread < 0.9))
                arms_up = lw[1] < sy + 1.4 * sw and rw[1] < sy + 1.4 * sw  # 팔이 너무 내려가 있지 않음
                if not guard and arms_up and spread < CLOSE_SPREAD:
                    closed = True
                elif closed and arms_up and spread > OPEN_SPREAD:
                    strokes += 1
                    closed = False
                    flash = time.time()
                for p in (lw, rw):
                    cv2.circle(frame, (int(p[0] * w), int(p[1] * h)), 14, (255, 220, 140), -1)

        sock.sendto(json.dumps({"seen": seen, "guard": guard, "strokes": strokes, "spread": round(spread, 2)}).encode(), (HOST, PORT))

        # 확인용 화면 (한글이 안 나와서 영어)
        col = (120, 255, 120) if seen else (80, 80, 255)
        cv2.putText(frame, "BODY OK" if seen else "STEP BACK - show shoulders & arms", (16, 36), cv2.FONT_HERSHEY_SIMPLEX, 0.9, col, 2)
        cv2.putText(frame, f"SWEEP x{strokes}", (16, 76), cv2.FONT_HERSHEY_SIMPLEX, 0.9,
                    (255, 255, 255) if time.time() - flash > 0.3 else (0, 255, 255), 2)
        cv2.putText(frame, "GUARD!" if guard else ("arms together..." if closed else "open arms wide!"), (16, 116),
                    cv2.FONT_HERSHEY_SIMPLEX, 0.9, (0, 200, 255) if guard else (220, 220, 220), 2)
        cv2.imshow("salcheon pose  (q: quit)", frame)
        if cv2.waitKey(1) & 0xFF == ord("q"):
            break

    cap.release()
    cv2.destroyAllWindows()


if __name__ == "__main__":
    main()
