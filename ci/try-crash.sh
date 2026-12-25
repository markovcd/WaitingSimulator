P=com.markovcd.waitingsimulator; O=out; mkdir -p $O
adb root; sleep 3; adb wait-for-device
adb shell settings put secure immersive_mode_confirmations confirmed
adb logcat -G 16M; adb logcat -c
adb install exports/WaitingSimulator.apk
adb shell monkey -p $P -c android.intent.category.LAUNCHER 1 >/dev/null; sleep 10
for i in $(seq 15); do
  adb shell input swipe 400 800 400 550 6000; sleep 4
  echo "ALIVE[$1 $i]: $(adb shell pidof $P)"
  case $i in 1|5|15) adb exec-out screencap -p > $O/shot$i.png ;; esac
done
adb logcat -d > $O/logcat.txt; adb logcat -b crash -d > $O/crash.txt; head -5 $O/crash.txt
