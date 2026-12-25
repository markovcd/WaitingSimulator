P=com.markovcd.waitingsimulator; O=out; mkdir -p $O
shot(){ adb exec-out screencap -p > $O/$1.png; }
alive(){ echo "ALIVE[$1]: $(adb shell pidof $P) focus=$(adb shell dumpsys window | grep mCurrentFocus | tail -1 | tr -d ' ')"; }
start(){ adb shell monkey -p $P -c android.intent.category.LAUNCHER 1 >/dev/null; }
back(){ [ -n "$(adb shell pidof $P)" ] || { start; sleep 20; adb shell input keyevent KEYCODE_ENTER; sleep 20; }; }
walk(){ adb shell "input motionevent DOWN $1 700; input motionevent MOVE $1 600; input motionevent MOVE $1 520; sleep $2; input motionevent UP $1 520"; }
adb shell cmd overlay enable com.android.internal.systemui.navbar.gestural
adb shell settings put secure immersive_mode_confirmations confirmed
adb logcat -G 16M; adb logcat -c
adb install exports/WaitingSimulator.apk
start; sleep 30; shot 01-menu; alive menu
adb shell wm size
adb shell input tap 1200 420; sleep 12; shot 01b-tapped; alive tapped
adb shell input keyevent KEYCODE_ENTER; sleep 25; shot 02-day; alive day
for i in 1 2 3 4; do walk 500 5; shot 03-walk-$i; alive walk-$i; adb shell input swipe 1200 500 1600 520 700; done
for n in 1 2 3 4; do adb shell input keyevent KEYCODE_F6; sleep 15; walk 500 6; shot 04-level-$n; alive level-$n; back; done
adb shell input swipe 1 600 600 600 250; sleep 4; shot 05-edge1; alive edge-swipe-1
adb shell input swipe 1 600 600 600 250; sleep 4; shot 05-edge2; alive edge-swipe-2
back
adb shell input keyevent KEYCODE_BACK; sleep 5; alive back-key
back
timeout 200 adb shell monkey -p $P --pct-touch 50 --pct-motion 50 --ignore-crashes --throttle 60 -s 7 1500 | tail -5; sleep 3; shot 07-monkey; alive monkey
adb shell run-as $P kill -SEGV $(adb shell pidof $P); sleep 5; start; sleep 25; shot 08-report; alive after-forced-crash
adb logcat -d > $O/logcat.txt; adb logcat -b crash -d > $O/crash.txt
head -150 $O/crash.txt
