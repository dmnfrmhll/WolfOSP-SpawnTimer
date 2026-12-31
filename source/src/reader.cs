using System;
using System.Drawing;
using System.Threading;
using System.Runtime.InteropServices;

class HudReader
{
    static int[, ] digits =
    {
        {
            4032,
            16368,
            31864,
            61500,
            61470,
            57374,
            57374,
            61470,
            61500,
            31864,
            16368,
            4064
        },
        {
            1536,
            1920,
            1984,
            1984,
            1920,
            1792,
            1792,
            1792,
            1792,
            1792,
            1792,
            1792
        },
        {
            16256,
            32736,
            61680,
            122928,
            122880,
            63488,
            32512,
            8128,
            1008,
            248,
            262136,
            131064
        },
        {
            32640,
            65520,
            123120,
            122912,
            122880,
            65280,
            130816,
            253952,
            245776,
            254200,
            131064,
            32736
        },
        {
            15360,
            15872,
            16128,
            16256,
            14816,
            15600,
            14456,
            14396,
            65534,
            65534,
            15360,
            14336
        },
        {
            32760,
            32764,
            28796,
            60,
            8188,
            32760,
            63536,
            61440,
            57368,
            61500,
            32764,
            8160
        },
        {
            8128,
            65520,
            61688,
            28,
            8158,
            32766,
            63614,
            57374,
            57372,
            63612,
            32760,
            8160
        },
        {
            262136,
            131064,
            131064,
            57344,
            61440,
            30720,
            15360,
            7680,
            3840,
            1792,
            1920,
            960
        },
        {
            8160,
            16376,
            28732,
            61468,
            32764,
            16368,
            32764,
            61470,
            61470,
            63548,
            32764,
            8176
        },
        {
            8128,
            32752,
            61560,
            122936,
            122936,
            127096,
            131056,
            122848,
            122880,
            63600,
            32760,
            8160
        }
    };
    static int ReadSlot(int[] rows)
    {
        int total = 0;
        foreach (int row in rows)
            total += Bits(row);
        if (total < 14)
            return -1;
        int result = -2, best = 999, next = 999;
        for (int d = 0; d < 10; d++)
        {
            int min = 999;
            for (int diff = -1; diff <= 1; diff++)
                for (int x = -2; x <= 2; x++)
                {
                    int loss = 0;
                    for (int y = 0; y < 12; y++)
                    {
                        int r = y + diff < 0 || y + diff >= 12 ? 0 : rows[y + diff];
                        loss += Bits((x < 0 ? r >> -x : r << x) ^ digits[d, y]);
                    }

                    min = Math.Min(min, loss);
                }

            if (min < best)
            {
                next = best;
                best = min;
                result = d;
            }
            else if (min < next)
                next = min;
        }

        return best <= 39 && next - best >= 4 ? result : -2;
    }

    static int Bits(int x)
    {
        int n = 0;
        while (x != 0)
        {
            n++;
            x &= x - 1;
        }

        return n;
    }

    public static int RTCW(Bitmap b)
    {
        int[] a = new int[12], c = new int[12];
        int label = 0;
        for (int y = 0; y < 12; y++)
            for (int x = 0; x < 144; x++)
            {
                if (x >= 65 && x < 100)
                    continue;
                Color p = b.GetPixel((int)((x + .5) * b.Width / 155), (int)((y + 7.5) * b.Height / 25));
                if ((p.R > 130 && p.R - p.G > 95 && p.R - p.B > 95) || (p.B > 155 && p.B - p.R > 110 && p.B - p.G > 65))
                {
                    if (x < 65)
                        label++;
                    else if (x < 120)
                        a[y] |= 1 << (x - 100);
                    else if (x >= 124)
                        c[y] |= 1 << (x - 124);
                }
            }

        if (label < 125 || label > 315)
            return 0;
        int first = ReadSlot(a), second = ReadSlot(c);
        if (first < 0 || second == -2)
            return 0;
        return second < 0 ? first : first * 10 + second;
    }

    DesktopFrame grab = new DesktopFrame();
    public volatile int busy;
    public int result, stamp, sequence, color = -1;
    public IntPtr source;
    public int failed;
    public void Poll(IntPtr game, Rectangle area)
    {
        if (busy != 0)
            return;
        busy = 1;
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                using (var b = grab.Grab(game, area))
                {
                    if (b != null)
                    {
                        stamp = Environment.TickCount;
                        source = game;
                        result = RTCW(b);
                        color = -1;
                        if (result > 0)
                        {
                            int vote = 0;
                            for (int y = 0; y < b.Height; y++)
                                for (int x = 0; x < b.Width * 65 / 155; x++)
                                {
                                    Color p = b.GetPixel(x, y);
                                    if (p.R - p.B > 100)
                                        vote--;
                                    if (p.B - p.R > 100)
                                        vote++;
                                }

                            if (Math.Abs(vote) > 25)
                                color = vote > 0 ? 1 : 0;
                        }

                        failed = 0;
                        Interlocked.Increment(ref sequence);
                    }
                }
            }
            catch
            {
                grab.Dispose();
                failed++;
            }
            finally
            {
                busy = 0;
            }
        });
    }

    public void Pause()
    {
        if (busy != 0)
            return;
        grab.Dispose();
        source = IntPtr.Zero;
    }
}

class CountdownReader
{
    public int previous, stable, period, valid, wrap;
    public long first, last, edge, sync;
    public int Observe(int value, long now)
    {
        if (value < 1 || value > 99)
            return 0;
        if (now - last > 1700)
        {
            previous = 0;
            valid = 0;
            wrap = 0;
        }

        last = now;
        if (value != previous)
        {
            if (stable >= 2 && value == previous - 1 && now - first >= 250 && now - first <= 1550)
            {
                valid++;
                edge = now;
                if (wrap == previous && valid >= 1)
                {
                    period = wrap;
                    wrap = 0;
                }
            }
            else
            {
                wrap = previous == 1 && stable >= 2 && value >= 3 && value <= 90 && now - first < 1600 ? value : 0;
                valid = 0;
            }

            first = now;
            previous = value;
            stable = 1;
            return 0;
        }

        stable++;
        if (stable == 2 && valid >= 1 && edge == first)
        {
            sync = edge;
            return value;
        }

        return 0;
    }
}