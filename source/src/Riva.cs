using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Text;
using System.Threading;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

sealed class RtcwOsd : IDisposable
{
    const int Magic = 0x52545353;
    const string Owner = "RTCWSpawnTimer";
    MemoryMappedFile map;
    MemoryMappedViewAccessor v;
    int slot = -1;
    string last = "";
    long retry, refresh, checkAt;
    public int zoom = 1, api;
    public string Status = "Idle";
    static bool Valid(int count, int step, int offset, long cap, int minimum)
    {
        return count > 0 && count <= 4096 && step >= minimum && offset >= 40 && offset + (long)count * step <= cap;
    }

    bool Ready(long now)
    {
        if (v != null && v.ReadInt32(0) == Magic)
            return true;
        Dispose();
        if (now < retry)
            return false;
        retry = now + 1200;
        map = MemoryMappedFile.OpenExisting("RTSSSharedMemoryV2", MemoryMappedFileRights.ReadWrite);
        v = map.CreateViewAccessor();
        if (v.Capacity < 40 || v.ReadInt32(0) != Magic || v.ReadInt32(4) < 0x2000e || v.ReadInt32(4) >= 0x30000 || !Valid(v.ReadInt32(16), v.ReadInt32(8), v.ReadInt32(12), v.Capacity, 332) || !Valid(v.ReadInt32(28), v.ReadInt32(20), v.ReadInt32(24), v.Capacity, 4608))
        {
            Dispose();
            return false;
        }

        return true;
    }

    bool Mine(int p)
    {
        for (int i = 0; i < Owner.Length; i++)
            if (v.ReadByte(p + 256 + i) != Owner[i])
                return false;
        return v.ReadByte(p + 256 + Owner.Length) == 0;
    }

    void Write(int p, string t)
    {
        var bytes = Encoding.ASCII.GetBytes(t + "\0");
        v.WriteArray(p, bytes, 0, bytes.Length);
    }

    unsafe bool Send(string text)
    {
        if (v == null || v.ReadInt32(0) != Magic)
            return false;
        if (text.Length == 0 && slot < 0)
            return true;
        byte* ptr = null;
        v.SafeMemoryMappedViewHandle.AcquirePointer(ref ptr);
        try
        {
            ptr += v.PointerOffset;
            int* busy = (int*)(ptr + 36);
            if (Interlocked.CompareExchange(ref busy[0], 1, 0) != 0)
                return false;
            try
            {
                int start = v.ReadInt32(24), size = v.ReadInt32(20), count = v.ReadInt32(28);
                if (slot >= 0 && !Mine(slot))
                {
                    slot = -1;
                    last = "";
                }

                if (slot < 0 && text.Length > 0)
                {
                    int empty = -1;
                    for (int i = 1; i < count; i++)
                    {
                        int p = start + size * i;
                        if (Mine(p))
                        {
                            slot = p;
                            break;
                        }

                        if (empty < 0 && v.ReadByte(p + 256) == 0)
                            empty = p;
                    }

                    if (slot < 0)
                        slot = empty;
                    if (slot < 0)
                        return false;
                    Write(slot + 256, Owner);
                }

                if (slot < 0)
                    return true;
                v.Write(slot, (byte)0);
                if (v.ReadInt32(4) >= 0x20014 && size >= 299520)
                    v.Write(slot + 266752, (byte)0);
                Write(slot + 512, text);
                if (text.Length == 0)
                {
                    v.Write(slot + 256, (byte)0);
                    slot = -1;
                }

                last = text;
                v.Write(32, unchecked(v.ReadInt32(32) + 1));
                return true;
            }
            finally
            {
                Interlocked.Exchange(ref busy[0], 0);
            }
        }
        finally
        {
            v.SafeMemoryMappedViewHandle.ReleasePointer();
        }
    }

    public bool Update(int pid, long now, Func<int, string> format)
    {
        try
        {
            if (pid <= 0)
            {
                checkAt = 0;
                if (slot >= 0)
                    Send("");
                return false;
            }

            if (now < checkAt && slot >= 0)
                return true;
            checkAt = now + 60;
            if (!Ready(now))
                return false;
            api = 0;
            for (int i = 0, n = v.ReadInt32(16), p = v.ReadInt32(12), step = v.ReadInt32(8); i < n; i++, p += step)
            {
                if (v.ReadInt32(p) != pid)
                    continue;
                api = v.ReadInt32(p + 264) & 65535;
                zoom = Math.Max(1, Math.Min(8, v.ReadInt32(p + 324)));
                break;
            }

            if (api != 1)
            {
                Status = "No OpenGL client " + api;
                Send("");
                return false;
            }

            string text = format(zoom);
            if (slot >= 0 && last == text && now < refresh)
                return true;
            if (text.Length > 4094 || !Send(text))
                return slot >= 0 && last.Length > 0;
            refresh = now + 1000;
            Status = "OpenGL / " + zoom + " / " + text;
            return true;
        }
        catch (Exception e)
        {
            Status = e.Message;
            Dispose();
            return false;
        }
    }

    public void Dispose()
    {
        try
        {
            if (slot >= 0)
                for (int i = 0; i < 5 && !Send(""); i++)
                    Thread.Sleep(1);
        }
        catch (Exception)
        {
        }

        slot = -1;
        last = "";
        if (v != null)
        {
            v.Dispose();
            v = null;
        }

        if (map != null)
        {
            map.Dispose();
            map = null;
        }
    }
}

partial class ControlPanel
{
    readonly RtcwOsd osd = new RtcwOsd();
    string RtssText(Rectangle r, long now, int zoom)
    {
        var sb = new StringBuilder();
        int w = large ? 224 : 150, h = large ? 43 : 29;
        int a = hud.Count(hud.mine, now), b = hud.Count(1 - hud.mine, now);
        for (int i = 0; i < 2; i++)
        {
            Hud part = split && i == 1 ? other : hud;
            int width = split ? w / 2 : w;
            int center = ((r.Width - width) * part.nx + 5000) / 10000 + width / 2;
            if (!split)
                center += (i == 0 ? -17 * b - 8 : 17 * a + 8) * w / 224;
            int top = ((r.Height - h) * part.ny + 5000) / 10000;
            int x = Math.Max(0, center - (i == 0 ? a : b) * 17 * w / 224);
            int y = Math.Max(0, top - (large ? 8 : 6));
            int scale = (large ? 600 : 400) / zoom;
            sb.AppendFormat("<P={0},{1}><L{2}><C={3:X6}><S={4}>{5}<S><C>", x / zoom, y / zoom, i, Hud.palette[i].ToArgb() & 0xffffff, scale, hud.DisplaySeconds(hud.Team(i), now).ToString(i == 1 && hud.DisplaySeconds(hud.Team(i), now) == 0 ? "00" : "0"));
        }

        return sb.ToString();
    }
}