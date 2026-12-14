#!/bin/zsh
set -eu
cd "${0:A:h}"
adb="${UNITY_ROOT:-/Applications/Unity/Hub/Editor/6000.0.46f1}/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb"
if [[ ! -s Quest3-SIID.apk ]] || ! grep -q 'ELBOW_APK_BUILD_SUCCEEDED' Build.log; then
    echo "请先成功运行 Build.command。"
    exit 1
fi
"$adb" devices
if [[ "$("$adb" -d get-state 2>/dev/null || true)" != device ]]; then
    echo "请仅连接一台 USB 设备，开启开发者模式并在头显中允许此 Mac 调试。"
    exit 1
fi
model=$("$adb" -d shell getprop ro.product.model | tr -d '\r')
if [[ "$model" != "Quest 3" && "$model" != "Meta Quest 3" ]]; then
    echo "未识别为 Quest 3，已停止。设备型号 $model"
    exit 1
fi
"$adb" -d install -r Quest3-SIID.apk
echo "安装完成。头显打开 Quest 3 Elbow Study，在 Mac 双击 Start.command。"
