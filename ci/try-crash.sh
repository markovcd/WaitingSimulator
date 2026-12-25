P=com.markovcd.waitingsimulator; O=out; mkdir -p $O
adb root; sleep 3; adb wait-for-device
adb shell settings put secure immersive_mode_confirmations confirmed
adb logcat -G 16M; adb logcat -c
adb install exports/WaitingSimulator.apk
SRV=$(find $ANDROID_NDK_LATEST_HOME $ANDROID_NDK_HOME $ANDROID_NDK -path '*x86_64/lldb-server' 2>/dev/null | head -1)
LLDB=$(find $ANDROID_NDK_LATEST_HOME $ANDROID_NDK_HOME $ANDROID_NDK -path '*linux-x86_64/bin/lldb*' 2>/dev/null | grep -E 'lldb(.sh)?$' | sort | tail -1)
echo "$SRV | $LLDB"
adb shell monkey -p $P -c android.intent.category.LAUNCHER 1 >/dev/null; sleep 5
if [ "$1" = base ]; then
  adb push $SRV /data/local/tmp/ >/dev/null; adb shell chmod 755 /data/local/tmp/lldb-server
  PID=$(adb shell pidof $P)
  (adb shell "/data/local/tmp/lldb-server g 127.0.0.1:5039 --attach $PID" > $O/server.txt 2>&1 &)
  adb forward tcp:5039 tcp:5039; sleep 4
  { echo "settings set target.process.stop-on-exec false"; echo "process handle SIGSEGV SIGBUS SIGABRT SIGILL SIGFPE -s true -p true -n true"; echo "process handle SIGPWR SIGXCPU SIGRTMIN SIGUSR1 SIGUSR2 SIG33 SIG34 SIG35 SIG36 SIG37 SIG38 -s false -p true -n false"; echo "breakpoint set -n exit"; for i in 1 2 3 4 5 6 7 8; do echo continue; echo "thread info"; echo "bt 40"; echo "register read"; echo "disassemble -c 6"; done; echo "thread list"; echo "image list -o -f libgodot_android.so"; } > cmds
  timeout 240 $LLDB -b -o "gdb-remote 5039" -s cmds > $O/lldb.txt 2>&1
  tail -c 15000 $O/lldb.txt
else
  for i in $(seq 12); do sleep 10; echo "ALIVE[$1 $i]: $(adb shell pidof $P)"; done
fi
adb exec-out screencap -p > $O/end.png
adb logcat -d > $O/logcat.txt; adb logcat -b crash -d > $O/crash.txt; head -5 $O/crash.txt
