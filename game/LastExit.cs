using System.Globalization;
using System.Text;
using Godot;

namespace WaitingSimulator.Game;

/// <summary>How Android says the game's last runs ended, with the crashed thread's stack, as text to paste into a report.</summary>
internal static class LastExit
{
    public static string Read()
    {
        try
        {
            var activity = Engine.GetSingleton("AndroidRuntime").Call("getActivity").AsGodotObject();
            var manager = activity.Call("getSystemService", "activity").AsGodotObject();
            var exits = manager.Call("getHistoricalProcessExitReasons", activity.Call("getPackageName"), 0, 6).AsGodotObject();
            var text = new StringBuilder($"{OS.GetModelName()}, {OS.GetVersion()}, {RenderingServer.GetVideoAdapterName()} {RenderingServer.GetVideoAdapterApiVersion()}, exits {exits.Call("size")}\n");
            for (var i = 0; i < exits.Call("size").AsInt32(); i++)
            {
                var exit = exits.Call("get", i).AsGodotObject();
                text.Append(CultureInfo.InvariantCulture, $"#{i} reason {exit.Call("getReason")} status {exit.Call("getStatus")} pss {exit.Call("getPss")} at {exit.Call("getTimestamp")}: {exit.Call("getDescription")}\n");
                if (exit.Call("getTraceInputStream").AsGodotObject() is { } stream && text.Length < 12000)
                {
                    text.Append(Tombstone(stream.Call("readAllBytes").AsByteArray()));
                }
            }

            return text.ToString();
        }
        catch (Exception exception)
        {
            return exception.ToString();
        }
    }

    // Android's tombstone.proto: 6 the crashed thread, 10 the signal, 14 the abort message, 16 a map of threads.
    private static string Tombstone(byte[] bytes)
    {
        var text = new StringBuilder();
        var fields = Fields(bytes);
        var crashed = fields.FirstOrDefault(field => field.Id == 6).Number;
        foreach (var (id, _, data) in fields)
        {
            if (id == 10)
            {
                text.Append("signal: " + string.Join(' ', Fields(data).Select(field => field.Data.Length is > 0 and < 40 ? Encoding.UTF8.GetString(field.Data) : field.Number.ToString("x", CultureInfo.InvariantCulture))) + "\n");
            }
            else if (id == 14)
            {
                text.Append("abort: " + Encoding.UTF8.GetString(data) + "\n");
            }
            else if (id == 16 && Fields(data) is var entry && entry.FirstOrDefault(field => field.Id == 1).Number == crashed)
            {
                foreach (var (part, _, value) in Fields(entry.First(field => field.Id == 2).Data))
                {
                    if (part == 2)
                    {
                        text.Append("thread: " + Encoding.UTF8.GetString(value) + "\n");
                    }
                    else if (part == 4)
                    {
                        var frame = Fields(value);
                        string Said(int wanted) => Encoding.UTF8.GetString(frame.FirstOrDefault(field => field.Id == wanted).Data ?? []);
                        text.Append(CultureInfo.InvariantCulture, $"  {frame.FirstOrDefault(field => field.Id == 1).Number:x} {Said(6).Split('/')[^1]} {Said(4)}\n");
                    }
                }
            }
        }

        return text.Length > 0 ? text.ToString() : Encoding.UTF8.GetString(bytes[..Math.Min(bytes.Length, 6000)]) + "\n";
    }

    private static List<(int Id, ulong Number, byte[] Data)> Fields(byte[] bytes)
    {
        var found = new List<(int, ulong, byte[])>();
        var at = 0;
        ulong Varint()
        {
            var value = 0UL;
            for (var shift = 0; at < bytes.Length && shift < 64; shift += 7)
            {
                var next = bytes[at++];
                value |= (ulong)(next & 0x7f) << shift;
                if (next < 0x80)
                {
                    break;
                }
            }

            return value;
        }

        while (at < bytes.Length)
        {
            var tag = Varint();
            var (id, kind) = ((int)(tag >> 3), (int)(tag & 7));
            if (kind == 0)
            {
                found.Add((id, Varint(), []));
            }
            else if (kind == 2 && Varint() is var length && length <= (ulong)(bytes.Length - at))
            {
                found.Add((id, 0, bytes[at..(at + (int)length)]));
                at += (int)length;
            }
            else
            {
                break;
            }
        }

        return found;
    }
}
