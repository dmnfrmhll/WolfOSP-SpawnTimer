using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Diagnostics;

// Read locally recorded game metadata only. Static bit codes correspond to the
// RTCW MSG byte frequencies. No network connection or game memory access.
class Replay
{
    static readonly int[] codes =
    {
        6,
        59,
        200,
        236,
        417,
        273,
        144,
        127,
        53,
        180,
        233,
        139,
        147,
        109,
        313,
        684,
        165,
        600,
        1008,
        1016,
        1501,
        2035,
        1579,
        1827,
        756,
        1421,
        1195,
        1891,
        1515,
        323,
        591,
        468,
        119,
        1235,
        580,
        1741,
        1989,
        2041,
        1805,
        1997,
        660,
        1452,
        1075,
        1044,
        1649,
        1776,
        1012,
        376,
        167,
        451,
        495,
        919,
        339,
        433,
        525,
        865,
        519,
        753,
        921,
        1425,
        1315,
        700,
        836,
        1523,
        463,
        208,
        252,
        132,
        289,
        337,
        640,
        624,
        829,
        1123,
        1751,
        1905,
        925,
        1707,
        1479,
        1843,
        812,
        1181,
        1387,
        1899,
        1491,
        1393,
        1507,
        1587,
        1239,
        1739,
        880,
        680,
        711,
        773,
        747,
        472,
        755,
        316,
        939,
        911,
        663,
        176,
        321,
        847,
        92,
        296,
        701,
        708,
        408,
        655,
        268,
        435,
        389,
        396,
        327,
        377,
        217,
        192,
        279,
        281,
        331,
        481,
        419,
        371,
        367,
        232,
        136,
        229,
        95,
        169,
        204,
        253,
        271,
        387,
        257,
        391,
        359,
        487,
        343,
        372,
        971,
        964,
        641,
        589,
        817,
        1379,
        896,
        2007,
        1067,
        1349,
        1131,
        1085,
        1835,
        1273,
        1251,
        1605,
        1323,
        1073,
        2027,
        1465,
        788,
        1529,
        1331,
        1068,
        1757,
        1473,
        1821,
        1489,
        824,
        1121,
        1763,
        1861,
        1643,
        1229,
        1227,
        1357,
        568,
        1985,
        1597,
        1980,
        1221,
        1964,
        2019,
        1689,
        2003,
        1556,
        1539,
        1468,
        1693,
        1921,
        1635,
        1165,
        340,
        771,
        349,
        96,
        137,
        1991,
        1799,
        440,
        1009,
        1580,
        1093,
        1027,
        1309,
        1477,
        1869,
        1053,
        512,
        1977,
        1245,
        1409,
        1293,
        1209,
        1485,
        1940,
        1469,
        1428,
        1933,
        1368,
        1981,
        1217,
        2013,
        1272,
        721,
        657,
        1177,
        1784,
        1059,
        1137,
        1747,
        1937,
        201,
        1585,
        1287,
        1633,
        1571,
        280,
        1541,
        1729,
        1495,
        1264,
        1733,
        1792,
        2001,
        1960,
        1565,
        3328,
        1029,
        1880,
        1785,
        1448,
        1721,
        1677,
        175,
        100
    };
    static readonly int[] table = MakeTable();
    static int[] MakeTable()
    {
        int[] a = new int[4096];
        for (int j = 0; j < codes.Length; j++)
        {
            int c = codes[j], n = 0;
            while (c > 1)
            {
                c >>= 1;
                n++;
            }

            for (int i = codes[j] - (1 << n); i < a.Length; i += 1 << n)
                a[i] = (n << 8) | j;
        }

        return a;
    }

    byte[] b;
    int bit, end, slot = -1;
    public string map = "";
    public int axis, allies, team, changes;
    public long offset;
    public int server = -1, startTime = -1, limit, observed;
    public int LeftMs
    {
        get
        {
            return server < 0 || startTime < 0 || server < startTime || limit <= 0 ? -1 : limit - (server - startTime);
        }
    }

    int Read(int n = 1)
    {
        int value = 0;
        for (int k = 0; k < n; k++)
        {
            int i = bit >> 3;
            if (bit >= end)
                throw new InvalidDataException();
            int t = table[((b[i] | b[i + 1] << 8 | b[i + 2] << 16) >> (bit & 7)) & 4095];
            if (t == 0 || (bit += t >> 8) > end)
                throw new InvalidDataException();
            value |= (t & 255) << (8 * k);
        }

        return value;
    }

    string Str()
    {
        var s = new StringBuilder();
        int c;
        while ((c = Read()) != 0)
        {
            if (s.Length >= 16384)
                throw new InvalidDataException();
            s.Append((char)c);
        }

        return s.ToString();
    }

    static string Field(string s, string key)
    {
        string[] parts = s.Trim('"', ' ', '\\').Split('\\');
        for (int i = 0; i + 1 < parts.Length; i += 2)
            if (string.Equals(parts[i], key, StringComparison.OrdinalIgnoreCase))
                return parts[i + 1];
        return "";
    }

    static int Seconds(string s)
    {
        int v;
        return int.TryParse(s, out v) && v >= 1000 && v <= 999000 ? (v + 500) / 1000 : 0;
    }

    void Config(int id, string s)
    {
        s = s.Trim();
        if (id == 13)
            int.TryParse(s.Trim().Trim('"'), out startTime);
        if (id == 0)
        {
            double minutes;
            if (double.TryParse(Field(s, "timelimit"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out minutes) && minutes > 0 && minutes < 1000)
                limit = (int)Math.Round(minutes * 60000);
            string name = Field(s, "mapname");
            if (Regex.IsMatch(name, @"^[a-zA-Z0-9_.-]{1,80}$"))
                map = name.ToLowerInvariant();
            axis = Seconds(Field(s, "g_redlimbotime"));
            allies = Seconds(Field(s, "g_bluelimbotime"));
        }

        if (id == slot)
        {
            int v;
            int side = int.TryParse(Field(s, "t"), out v) && v >= 1 && v <= 3 ? v : 0;
            if (side != team)
            {
                changes++;
                team = side;
            }
        }
    }

    void Header()
    {
        int first = 576;
        slot = -1;
        for (int pos = Math.Max(0, end - 128); pos < end - 17; pos++)
        {
            bit = pos;
            try
            {
                if (Read() != 8)
                    continue;
                int who = Read(4);
                if (who < 0 || who >= 64)
                    continue;
                Read(4);
                if (Read() != 8 || end - bit > 8)
                    continue;
                if (slot >= 0 && slot != first + who)
                {
                    slot = -1;
                    break;
                }

                slot = first + who;
            }
            catch (InvalidDataException)
            {
            }
        }

        bit = 0;
        Read(4);
        if (Read() != 2)
            throw new InvalidDataException();
        Read(4);
        while (Read() == 3)
        {
            int id = Read(2);
            if (id == 0 || id == 13 || id == slot)
                Config(id, Str());
            else
                while (Read() != 0)
                {
                }
        }
    }

    void Update()
    {
        bit = 0;
        Read(4);
        for (int j = 0; j < 100; j++)
        {
            int op = Read();
            if (op == 1)
                continue;
            if (op == 7)
            {
                int stamp = Read(4);
                if (stamp != server)
                {
                    server = stamp;
                    observed = Environment.TickCount;
                }

                return;
            }

            if (op != 5)
                return;
            Read(4);
            string line = Str();
            if (!line.StartsWith("cs ", StringComparison.Ordinal))
                continue;
            int at = line.IndexOf(' ', 3), id;
            if (at > 3 && int.TryParse(line.Substring(3, at - 3), out id) && (id == slot || id == 13 || id == 0))
                Config(id, line.Substring(at + 1));
        }
    }

    public void ReadFile(string path)
    {
        using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var r = new BinaryReader(f))
        {
            if (f.Length < offset)
            {
                offset = 0;
                server = startTime = -1;
                limit = 0;
                team = axis = allies = 0;
                map = "";
            }

            f.Position = offset;
            long max = Math.Min(f.Length, offset + 8388608);
            while (f.Position + 8 <= max)
            {
                r.ReadInt32();
                int n = r.ReadInt32();
                if (n <= 0 || n > 262144 || f.Position + n > max)
                    break;
                if (b == null || b.Length < n + 3)
                    b = new byte[n + 3];
                if (f.Read(b, 0, n) != n)
                    break;
                b[n] = b[n + 1] = b[n + 2] = 0;
                end = n * 8;
                if (offset == 0)
                    Header();
                else
                    try
                    {
                        Update();
                    }
                    catch (InvalidDataException)
                    {
                    }

                offset = f.Position;
            }
        }
    }
}

class MatchInfo
{
    public string name = "", source = "";
    public int team, red, blue, process;
    public int serverMs = -1, leftMs = -1, observed, roundStart;
}

class MatchWatch
{
    public volatile MatchInfo info = new MatchInfo();
    public volatile bool busy;
    public static readonly string Docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    string file = "", logMap = "";
    Replay replay = new Replay();
    DateTime start;
    int pid;
    long logSize = -1;
    static string ReadLog(string path)
    {
        using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        {
            f.Position = Math.Max(0, f.Length - 262144);
            using (var sr = new StreamReader(f))
                return sr.ReadToEnd();
        }
    }

    static Regex level = new Regex(@"(?:maps[/\\]([a-z0-9_.-]+)\.bsp|\\mapname\\([a-z0-9_.-]+))", RegexOptions.IgnoreCase);
    public static string LogMap(string text)
    {
        var hits = level.Matches(text);
        if (hits.Count == 0)
            return "";
        var m = hits[hits.Count - 1];
        return (m.Groups[1].Value + m.Groups[2].Value).ToLowerInvariant();
    }

    string logPath = "";
    public void Poll(int id, string dir = null)
    {
        if (dir == null)
            dir = Path.Combine(Docs, @"WolfOSP\osp");
        if (busy)
            return;
        busy = true;
        System.Threading.ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                if (pid != id)
                {
                    using (var proc = Process.GetProcessById(id))
                        start = proc.StartTime.ToUniversalTime().AddSeconds(-1);
                    pid = id;
                    file = logMap = "";
                    replay = new Replay();
                    logSize = -1;
                }

                FileInfo best = null, log = null;
                try
                {
                    var candidate = new FileInfo(Path.Combine(dir, "rtcwconsole.log"));
                    if (candidate.Exists && candidate.LastWriteTimeUtc >= start && (log == null || candidate.LastWriteTimeUtc > log.LastWriteTimeUtc))
                        log = candidate;
                    string folder = Path.Combine(dir, "demos");
                    if (Directory.Exists(folder))
                        foreach (string path in Directory.EnumerateFiles(folder, "*.dm_*", SearchOption.AllDirectories))
                        {
                            var f = new FileInfo(path);
                            if (!f.Exists || f.Length < 12 || f.CreationTimeUtc < start && f.LastWriteTimeUtc < start)
                                continue;
                            if (best == null || f.CreationTimeUtc > best.CreationTimeUtc)
                                best = f;
                        }
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }

                if (log != null && (log.FullName != logPath || log.Length != logSize))
                {
                    string found = LogMap(ReadLog(log.FullName));
                    if (found.Length > 0 || log.Length < logSize || log.FullName != logPath)
                        logMap = found;
                    logSize = log.Length;
                    logPath = log.FullName;
                }

                if (best != null)
                {
                    if (file != best.FullName)
                    {
                        replay = new Replay();
                        file = best.FullName;
                    }

                    if (best.Length > replay.offset)
                        replay.ReadFile(file);
                }

                bool live = replay.map != "" && (logMap == "" || logMap == replay.map || best != null && log != null && best.CreationTimeUtc > log.LastWriteTimeUtc);
                var result = new MatchInfo
                {
                    process = id,
                    name = live ? replay.map : logMap,
                    source = live ? file : logMap
                };
                if (live)
                {
                    result.red = replay.axis;
                    result.blue = replay.allies;
                    result.team = replay.team;
                    result.serverMs = replay.server;
                    result.leftMs = replay.LeftMs;
                    result.observed = replay.observed;
                    result.roundStart = replay.startTime;
                }

                info = result;
            }
            catch (Exception)
            {
            }
            finally
            {
                busy = false;
            }
        });
    }
}