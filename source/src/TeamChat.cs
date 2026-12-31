using System;
using System.IO;
using System.Windows.Forms;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;

partial class ControlPanel
{
    Keys shareKey = Keys.XButton1;
    string teamPath, lastChat;
    long marked = -1, nextChat;
    int markTick, markRound, markSeconds = -1;
    static string GameKey(Keys k)
    {
        if (k >= Keys.A && k <= Keys.Z)
            return k.ToString();
        if (k >= Keys.D0 && k <= Keys.D9)
            return ((int)k - (int)Keys.D0).ToString();
        if (k >= Keys.F1 && k <= Keys.F12)
            return k.ToString();
        switch (k)
        {
            case Keys.XButton1:
                return "MOUSE4";
            case Keys.XButton2:
                return "MOUSE5";
            case Keys.MButton:
                return "MOUSE3";
            case Keys.LButton:
                return "MOUSE1";
            case Keys.RButton:
                return "MOUSE2";
            case Keys.Home:
                return "HOME";
            case Keys.End:
                return "END";
            case Keys.Insert:
                return "INS";
            case Keys.Delete:
                return "DEL";
            case Keys.PageUp:
                return "PGUP";
            case Keys.PageDown:
                return "PGDN";
            case Keys.Up:
                return "UPARROW";
            case Keys.Down:
                return "DOWNARROW";
            case Keys.Left:
                return "LEFTARROW";
            case Keys.Right:
                return "RIGHTARROW";
        }

        return "";
    }

    const string DefaultMessage = "^1ENEMY ^7SPAWNTIME^0: ^7{times}";
    string shareText = DefaultMessage;
    static bool ValidTemplate(string text)
    {
        if (text == null || text.Length > 72 || text.Contains("//") || text.Contains("..\\") || text.IndexOf("{times}", StringComparison.Ordinal) != text.LastIndexOf("{times}", StringComparison.Ordinal))
            return false;
        foreach (char c in text)
            if (c < ' ' || c > '~' || c == '"' || c == ';' || c == '\\' || c == '$')
                return false;
        return true;
    }

    static string FormatMessage(string text, List<string> list)
    {
        if (!ValidTemplate(text) || String.IsNullOrWhiteSpace(text))
            text = DefaultMessage;
        if (!text.Contains("{times}"))
            text = text.Trim() + " {times}";
        string divider = text == DefaultMessage ? " ^0/^7 " : " / ";
        var result = new List<string>();
        foreach (string item in list)
        {
            result.Add(item);
            if (text.Replace("{times}", String.Join(divider, result.ToArray())).Length > 140)
            {
                result.RemoveAt(result.Count - 1);
                break;
            }
        }

        return "say_team \"" + text.Replace("{times}", String.Join(divider, result.ToArray())) + "\"";
    }

    string bindPath;
    static string BindingCommands(string dir, string key, string script)
    {
        var bindings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string cfg in new[]
        {
            "wolfconfig_mp.cfg",
            "autoexec.cfg"
        }

        )
        {
            string path = Path.Combine(dir, cfg);
            if (!File.Exists(path))
                continue;
            foreach (string line in File.ReadLines(path, Encoding.Default))
            {
                var m = Regex.Match(line, @"^\s*bind\s+""?([a-z0-9]+)""?\s+(.+)$", RegexOptions.IgnoreCase);
                if (m.Success)
                    bindings[m.Groups[1].Value.ToUpperInvariant()] = m.Groups[2].Value.Trim().Trim('"');
            }
        }

        var commands = new StringBuilder();
        if (key != "")
            commands.AppendLine("set rtcwSPTShare \"execq " + script + "\"");
        if (key != "" && !bindings.ContainsKey(key))
            bindings[key] = "";
        foreach (var pair in bindings)
        {
            string previous = Regex.Replace(pair.Value, @"(?:^|;)\s*(?:execq spt_team_[0-9a-f]{32}\.cfg|vstr rtcwSPTShare)\s*$", "", RegexOptions.IgnoreCase);
            if (pair.Key != key && previous == pair.Value)
                continue;
            if (previous.Contains("\"") || previous.Length > 930)
                continue;
            string action = previous;
            if (pair.Key == key)
                action += (action.Length == 0 ? "" : ";") + "vstr rtcwSPTShare";
            commands.AppendLine(action.Length == 0 ? "unbind " + pair.Key : "bind " + pair.Key + " \"" + action + "\"");
        }

        return commands.ToString();
    }

    void PrepareTeam(ProcessStartInfo info)
    {
        CloseTeam();
        string script = "spt_team_" + Guid.NewGuid().ToString("N") + ".cfg";
        string key = GameKey(shareKey);
        info.Arguments += " +set cl_autoRecordDemo 1";
        string commands = BindingCommands(profile, key, script);
        if (commands.Length != 0)
        {
            string filename = "spt_keys_" + Guid.NewGuid().ToString("N") + ".cfg";
            bindPath = Path.Combine(profile, filename);
            File.WriteAllText(bindPath, commands, Encoding.Default);
            info.Arguments = " +execq " + filename + " " + info.Arguments;
        }

        if (key == "")
            return;
        teamPath = Path.Combine(profile, script);
        SetMessage("");
    }

    void CloseTeam()
    {
        if (bindPath != null)
            try
            {
                File.Delete(bindPath);
                bindPath = null;
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }

        if (teamPath != null)
            try
            {
                File.Delete(teamPath);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }

        teamPath = lastChat = null;
        marked = -1;
        markSeconds = -1;
    }

    void SetMessage(string msg)
    {
        if (teamPath == null || msg == lastChat)
            return;
        string command = msg == "" ? "echo ^1Mark an enemy spawn first or wait for the match clock" : msg;
        try
        {
            File.WriteAllText(teamPath, command + "\n", Encoding.ASCII);
            lastChat = msg;
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    string SayTeam(int seconds, int period, int elapsed)
    {
        if (seconds < 0 || period < 3 || period > 999 || elapsed < 0)
            return "";
        var list = new List<string>();
        if (60 % period == 0)
        {
            for (int s = seconds % period; s < 60; s += period)
                list.Add(s.ToString("00"));
        }
        else
        {
            int next = seconds - (elapsed / period + 1) * period;
            for (int n = 0; n < 2 && next >= 0; n++, next -= period)
                list.Add((next / 60).ToString() + ":" + (next % 60).ToString("00"));
        }

        if (list.Count == 0)
            return "";
        if (estimatedEnemy && list.Count > 0)
            list[0] = "~" + list[0];
        return FormatMessage(shareText, list);
    }

    void TrackChat(long now)
    {
        if (teamPath == null)
            return;
        if (launched == null || launched.HasExited)
        {
            CloseTeam();
            return;
        }

        if (marked < 0)
        {
            if (side >= 0 && hud.waves[1 - side].automatic && now >= nextChat)
            {
                nextChat = now + 100;
                Wave enemy = hud.waves[1 - side];
                int lag = unchecked(Environment.TickCount - current.observed);
                if (lag < 0 || lag > 1800 || current.leftMs <= lag || current.process != launched.Id)
                    SetMessage("");
                else
                {
                    int elapsed = (int)((now - enemy.start) % (enemy.seconds * 1000));
                    SetMessage(SayTeam((current.leftMs - lag + elapsed + 500) / 1000, enemy.seconds, elapsed / 1000));
                }
            }
            return;
        }
        if (side < 0 || current.process != launched.Id || hud.waves[1 - side].start != marked || current.roundStart != markRound)
        {
            marked = -1;
            SetMessage("");
            return;
        }

        if (now < nextChat)
            return;
        nextChat = now + 100;
        int age = unchecked(Environment.TickCount - current.observed);
        if (age < 0 || age > 1800 || current.leftMs <= age || current.team < 1 || current.team > 2)
        {
            SetMessage("");
            return;
        }

        if (markSeconds < 0)
        {
            int offset = unchecked(current.observed - markTick);
            if (Math.Abs((long)offset) > 2200)
                return;
            markSeconds = (current.leftMs + offset) / 1000;
        }

        SetMessage(SayTeam(markSeconds, hud.waves[1 - side].seconds, (int)((now - marked) / 1000)));
    }
}