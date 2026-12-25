using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace common.utils;

public static class IniFile
{
  static readonly char[] Ends = ['\r', '\n'];

  static List<string> ReadLines(string filepath)
  {
    if (!File.Exists(filepath))
    {
      return [];
    }

    return [.. File.ReadAllLines(filepath)];
  }

  static void WriteLines(string filepath, IEnumerable<string> lines)
  {
    var directory = Path.GetDirectoryName(filepath);
    if (!string.IsNullOrEmpty(directory))
    {
      Directory.CreateDirectory(directory);
    }

    File.WriteAllText(filepath, string.Join("\n", lines) + "\n", Utils.Utf8EncodingNoBom);
  }

  static bool IsSectionHeader(string line, out string section)
  {
    var trimmed = line.Trim();
    if (trimmed.Length >= 3 && trimmed[0] == '[' && trimmed[^1] == ']')
    {
      section = trimmed.Substring(1, trimmed.Length - 2).Trim();
      return true;
    }

    section = string.Empty;
    return false;
  }

  static bool TryParseKeyValue(string line, out string key, out string value)
  {
    var trimmed = line.Trim();
    if (trimmed.Length == 0 || trimmed[0] == '#' || trimmed[0] == ';')
    {
      key = string.Empty;
      value = string.Empty;
      return false;
    }

    int eq = trimmed.IndexOf('=');
    if (eq <= 0)
    {
      key = string.Empty;
      value = string.Empty;
      return false;
    }

    key = trimmed.Substring(0, eq).Trim();
    value = trimmed.Substring(eq + 1).Trim();
    return key.Length > 0;
  }

  static (int Start, int End) FindSection(List<string> lines, string section)
  {
    int start = -1;
    for (int i = 0; i < lines.Count; i++)
    {
      if (IsSectionHeader(lines[i], out var current) &&
        current.Equals(section, StringComparison.OrdinalIgnoreCase))
      {
        start = i;
        break;
      }
    }

    if (start < 0)
    {
      return (-1, -1);
    }

    int end = lines.Count;
    for (int i = start + 1; i < lines.Count; i++)
    {
      if (IsSectionHeader(lines[i], out _))
      {
        end = i;
        break;
      }
    }

    return (start, end);
  }

  public static string? GetValue(string filepath, string section, string key)
  {
    var lines = ReadLines(filepath);
    var (start, end) = FindSection(lines, section);
    if (start < 0)
    {
      return null;
    }

    for (int i = start + 1; i < end; i++)
    {
      if (TryParseKeyValue(lines[i], out var currentKey, out var value) &&
        currentKey.Equals(key, StringComparison.OrdinalIgnoreCase))
      {
        return value;
      }
    }

    return null;
  }

  public static void SetValue(string filepath, string section, string key, string value)
  {
    var lines = ReadLines(filepath);
    var (start, end) = FindSection(lines, section);
    if (start < 0)
    {
      if (lines.Count > 0 && lines[^1].Trim().Length > 0)
      {
        lines.Add(string.Empty);
      }
      lines.Add($"[{section}]");
      lines.Add($"{key}={value}");
      WriteLines(filepath, lines);
      return;
    }

    int insertAt = end;
    while (insertAt > start + 1 && lines[insertAt - 1].Trim().Length == 0)
    {
      insertAt--;
    }

    for (int i = start + 1; i < end; i++)
    {
      if (TryParseKeyValue(lines[i], out var currentKey, out _) &&
        currentKey.Equals(key, StringComparison.OrdinalIgnoreCase))
      {
        lines[i] = $"{key}={value}";
        WriteLines(filepath, lines);
        return;
      }
    }

    lines.Insert(insertAt, $"{key}={value}");
    WriteLines(filepath, lines);
  }

  public static void AppendLinesToSection(string filepath, string section, IEnumerable<string> newLines)
  {
    var lines = ReadLines(filepath);
    var (start, end) = FindSection(lines, section);
    if (start < 0)
    {
      if (lines.Count > 0 && lines[^1].Trim().Length > 0)
      {
        lines.Add(string.Empty);
      }
      lines.Add($"[{section}]");
      lines.AddRange(newLines);
      WriteLines(filepath, lines);
      return;
    }

    int insertAt = end;
    while (insertAt > start + 1 && lines[insertAt - 1].Trim().Length == 0)
    {
      insertAt--;
    }

    lines.InsertRange(insertAt, newLines);
    WriteLines(filepath, lines);
  }

  public static void ReplaceSection(string filepath, string section, IEnumerable<string> newLines)
  {
    var lines = ReadLines(filepath);
    var (start, end) = FindSection(lines, section);
    if (start >= 0)
    {
      int removeCount = end - start;
      lines.RemoveRange(start, removeCount);
    }

    if (lines.Count > 0 && lines[^1].Trim().Length > 0)
    {
      lines.Add(string.Empty);
    }

    lines.Add($"[{section}]");
    lines.AddRange(newLines);
    WriteLines(filepath, lines);
  }
}
