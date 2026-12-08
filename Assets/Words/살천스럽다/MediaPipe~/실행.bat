@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo [살천스럽다] 몸 인식 준비 중... (처음 한 번은 설치 때문에 몇 분 걸려요)
python --version >nul 2>&1
if errorlevel 1 goto nopy
python -m pip install --quiet --upgrade mediapipe opencv-python
if errorlevel 1 goto nopy
python salcheon_pose.py %1
pause
exit /b

:nopy
echo.
echo 파이썬이 없거나 설치에 실패했어요.
echo python.org 에서 파이썬을 설치하고, 설치 화면 맨 아래
echo "Add python.exe to PATH" 를 꼭 체크한 뒤 이 파일을 다시 실행해 주세요.
pause
