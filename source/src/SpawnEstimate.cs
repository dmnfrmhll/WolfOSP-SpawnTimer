using System;

partial class ControlPanel
{
    // Team order is Axis, Allies. Never learn from a partial countdown.
    readonly int[] configured = new int[2];
    int observedOwn;
    bool estimatedEnemy;

    // Axis waves are ten seconds longer than Allies when enemy data is missing.
    static int EnemyPeriod(int team, int own)
    {
        if (own < 3 || own > 999 || (team != 0 && team != 1))
            return 0;
        int enemy = team == 0 ? own - 10 : own + 10;
        return enemy >= 3 && enemy <= 999 ? enemy : 0;
    }

    void ApplyPeriods()
    {
        estimatedEnemy = false;
        for (int i = 0; i < 2; i++)
            hud.waves[i].seconds = configured[i] > 0 ? configured[i] : 30;
        if (side < 0)
            return;

        int own = configured[side] > 0 ? configured[side] : observedOwn;
        if (own > 0)
            hud.waves[side].seconds = own;
        if (configured[1 - side] > 0)
            return;

        Wave enemy = hud.waves[1 - side];
        enemy.seconds = EnemyPeriod(side, own);
        estimatedEnemy = enemy.seconds > 0;
        if (!estimatedEnemy)
            enemy.automatic = false;
    }

    void ObserveOwnPeriod(int duration)
    {
        if (side < 0 || duration < 3 || duration > 90 || duration == observedOwn)
            return;
        observedOwn = duration;
        if (configured[side] == 0)
            ApplyPeriods();
    }

    bool unlisted;

    // RTCW uses server time modulo each team's period. Use the local wave
    // to correct snapshot latency, preserving the server's full cycle count.
    void SyncUnknownMap(long now, int tick)
    {
        if (!unlisted || side < 0 || current.team == 3)
            return;
        Wave mine = hud.waves[side], enemy = hud.waves[1 - side];
        if (configured[side] == 0 && observedOwn == 0)
            return;

        int age = unchecked(tick - current.observed);
        bool live = current.serverMs >= 0 && age >= 0 && age <= 1800;
        int ownMs = mine.seconds * 1000;
        long serverNow = (long)current.serverMs + age;
        if (live)
        {
            long phase = serverNow % ownMs;
            if (mine.start >= 0 && !mine.automatic)
            {
                long local = (now - mine.start) % ownMs;
                long delta = (local - phase + ownMs * 3 / 2) % ownMs - ownMs / 2;
                if (Math.Abs(delta) <= 1200)
                    serverNow += delta;
            }
            else
            {
                mine.start = now - phase;
                mine.automatic = true;
            }
        }

        if (enemy.manuallySet || enemy.seconds <= 0 || mine.start < 0)
            return;
        int enemyMs = enemy.seconds * 1000;
        if (live)
            enemy.start = now - ((serverNow % enemyMs + enemyMs) % enemyMs);
        else if (ownMs % enemyMs == 0)
            enemy.start = mine.start;
        else
            return; // A partial cycle cannot identify which server wave we saw.
        enemy.automatic = true;
    }
}
