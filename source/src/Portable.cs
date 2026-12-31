using System;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;

partial class ControlPanel
{
    static byte[] Embedded(string name)
    {
        using (var s = typeof(ControlPanel).Assembly.GetManifestResourceStream(name))
        {
            if (s == null)
                throw new IOException("Missing launcher resource " + name);
            using (var reader = new BinaryReader(s))
                return reader.ReadBytes((int)s.Length);
        }
    }

    static IEnumerable<string> MapRows(string path)
    {
        if (File.Exists(path))
            return File.ReadLines(path);
        return System.Text.Encoding.UTF8.GetString(Embedded("SpawnMaps.txt")).Split('\n');
    }

    static bool MatchesFile(string path, byte[] expected)
    {
        if (new FileInfo(path).Length != expected.Length)
            return false;
        byte[] actual = File.ReadAllBytes(path);
        for (int n = 0; n < actual.Length; n++)
            if (actual[n] != expected[n])
                return false;
        return true;
    }

    static void Supply(string folder, string name)
    {
        string dest = Path.Combine(folder, name);
        byte[] expected = Embedded(name);
        if (File.Exists(dest))
        {
            if (!MatchesFile(dest, expected))
                throw new IOException("A different version of " + name + " is in " + folder + ". Back it up and move it out of that folder before launching.");
            return;
        }

        Directory.CreateDirectory(folder);
        string temp = dest + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var f = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                f.Write(expected, 0, expected.Length);
            File.Move(temp, dest);
        }
        finally
        {
            if (File.Exists(temp))
                File.Delete(temp);
        }
    }

    static string PortableLayer()
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RTCWSpawnTimer", "v1.0.5-1", "layer");
        Supply(folder, "SpawnHUD.dll");
        Supply(folder, "SpawnHUD.json");
        return folder;
    }
}