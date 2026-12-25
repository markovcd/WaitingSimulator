set -x
P=com.markovcd.waitingsimulator; O=out; mkdir -p $O
shot(){ adb exec-out screencap -p > $O/$1.png; }
alive(){ echo "ALIVE[$1]: $(adb shell pidof $P)"; }
start(){ adb shell monkey -p $P -c android.intent.category.LAUNCHER 1 >/dev/null; }
adb logcat -G 16M; adb logcat -c
adb install exports/WaitingSimulator.apk
start; sleep 25; shot 01-menu; alive menu
adb shell input tap 1200 420; sleep 12; shot 01b-tapped; alive tapped
adb shell input keyevent KEYCODE_ENTER; sleep 20; shot 02-day; alive day
SIZE=$(adb shell wm size); echo "$SIZE"
# thumbs: walk on the left, look on the right, away from the edges
for i in 1 2 3 4 5 6; do adb shell input swipe 400 700 400 500 1500; adb shell input swipe 1200 500 1500 520 700; done
shot 03-played; alive played
for n in 1 2 3 4 5 6 7 8 9 10; do adb shell input keyevent KEYCODE_F6; sleep 12; shot 04-level-$n; alive level-$n; done
adb shell input keyevent KEYCODE_HOME; sleep 5; start; sleep 8; shot 05-resumed; alive resumed
adb shell input keyevent KEYCODE_BACK; sleep 5; shot 06-back; alive back
start; sleep 15; adb shell input keyevent KEYCODE_ENTER; sleep 15
adb shell monkey -p $P --pct-touch 50 --pct-motion 50 --ignore-crashes --throttle 60 -s 7 2500 | tail -5; sleep 3; shot 07-monkey; alive monkey
adb logcat -d > $O/logcat.txt; adb logcat -b crash -d > $O/crash.txt
grep -E 'godot|Godot|DEBUG|AndroidRuntime|mono|FATAL|am_kill|ActivityManager.*waiting' $O/logcat.txt | tail -150
cat $O/crash.txt | head -150
