using common.utils;
using common.utils.Logging;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace gen.emu.cfg;

public static class PresetManager
{
  const string DEFAULT_DIR_NAME = "_DEFAULT";

  static IEnumerable<string> CandidateDefaultDirectories(bool preferCurrentDirectory)
  {
    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    var paths = preferCurrentDirectory
      ? new[]
        {
          Path.Combine(Directory.GetCurrentDirectory(), DEFAULT_DIR_NAME),
          Path.Combine(AppContext.BaseDirectory, DEFAULT_DIR_NAME),
        }
      : new[]
        {
          Path.Combine(AppContext.BaseDirectory, DEFAULT_DIR_NAME),
          Path.Combine(Directory.GetCurrentDirectory(), DEFAULT_DIR_NAME),
        };

    foreach (var path in paths)
    {
      if (Directory.Exists(path) && seen.Add(Path.GetFullPath(path)))
      {
        yield return path;
      }
    }
  }

  static string? FindLayer(uint? layer, bool preferCurrentDirectory)
  {
    var layerName = layer?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
    foreach (var defaultDir in CandidateDefaultDirectories(preferCurrentDirectory))
    {
      var layerDir = Path.Combine(defaultDir, layerName);
      if (Directory.Exists(layerDir))
      {
        return layerDir;
      }
    }

    return null;
  }

  static void CopyDirectory(string sourceDir, string targetDir)
  {
    Directory.CreateDirectory(targetDir);
    foreach (var dir in Directory.GetDirectories(sourceDir, "*", SearchOption.AllDirectories))
    {
      var relative = Path.GetRelativePath(sourceDir, dir);
      Directory.CreateDirectory(Path.Combine(targetDir, relative));
    }

    foreach (var file in Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
    {
      var relative = Path.GetRelativePath(sourceDir, file);
      var targetFile = Path.Combine(targetDir, relative);
      Directory.CreateDirectory(Path.GetDirectoryName(targetFile)!);
      File.Copy(file, targetFile, overwrite: true);
    }
  }

  public static void CopyPreset(string outputDir, uint appid, int presetNumber, bool preferCurrentDirectory = false)
  {
    Directory.CreateDirectory(outputDir);

    int copiedLayers = 0;
    void CopyLayer(uint? layerId, string label)
    {
      var layerDir = FindLayer(layerId, preferCurrentDirectory);
      if (layerDir is null)
      {
        return;
      }

      CopyDirectory(layerDir, outputDir);
      copiedLayers++;
      Log.Instance.Write(Log.Kind.Debug, $"Copied {label} preset from '{layerDir}'");
    }

    CopyLayer(0, "base");
    CopyLayer((uint)Math.Clamp(presetNumber, 1, 9), "selected");
    CopyLayer(appid, "app");

    if (copiedLayers == 0)
    {
      Log.Instance.Write(Log.Kind.Warning, $"No {DEFAULT_DIR_NAME} preset folder was found, config templates are missing");
    }
  }
}
