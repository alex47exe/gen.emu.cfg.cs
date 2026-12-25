using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using common.utils;
using common.utils.Logging;

namespace console.gen.emu.cfg;

public static class AppIdFinder
{
  public static async Task RunAsync(string workingDirectory)
  {
    var folderName = Path.GetFileName(workingDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
    if (string.IsNullOrWhiteSpace(folderName))
    {
      folderName = new DirectoryInfo(workingDirectory).Name;
    }

    var searchTerm = folderName
      .Replace("®", string.Empty)
      .Replace("™", string.Empty)
      .Replace("\"", string.Empty)
      .Replace("'", string.Empty)
      .Replace("`", string.Empty)
      .Replace("...", ".")
      .Replace("..", ".")
      .Trim();
    searchTerm = Utils.CreateSafeName(searchTerm);

    Log.Instance.Write(Log.Kind.Info, $"Searching Steam for app matching '{searchTerm}'");

    using var http = new System.Net.Http.HttpClient
    {
      Timeout = TimeSpan.FromSeconds(20),
    };
    var url = $"https://store.steampowered.com/api/storesearch/?term={Uri.EscapeDataString(searchTerm)}&l=english&cc=US";
    var response = await http.GetStringAsync(url).ConfigureAwait(false);
    var items = JsonNode.Parse(response).GetKeyIgnoreCase("items").ToArraySafe();
    var result = items
      .Select(item => new
      {
        Id = (uint)item.GetKeyIgnoreCase("id").ToNumSafe(),
        Name = item.GetKeyIgnoreCase("name").ToStringSafe(),
      })
      .FirstOrDefault(item => item.Id != 0);
    if (result is null)
    {
      throw new InvalidOperationException($"No Steam app found for search term '{searchTerm}'");
    }

    Log.Instance.Write(Log.Kind.Success, $"Found appid {result.Id}: '{result.Name}'");

    var outputDir = Path.Combine(workingDirectory, "_steam_appid_");
    Directory.CreateDirectory(outputDir);
    File.WriteAllText(Path.Combine(outputDir, "game_appid.txt"), result.Id.ToString(), Utils.Utf8EncodingNoBom);
    File.WriteAllText(Path.Combine(outputDir, "game_name.txt"), result.Name, Utils.Utf8EncodingNoBom);

    try
    {
      var headerUrl = $"https://cdn.cloudflare.steamstatic.com/steam/apps/{result.Id}/header.jpg";
      var header = await http.GetByteArrayAsync(headerUrl).ConfigureAwait(false);
      await File.WriteAllBytesAsync(Path.Combine(outputDir, $"{result.Id}.jpg"), header).ConfigureAwait(false);
    }
    catch (Exception ex)
    {
      Log.Instance.Write(Log.Kind.Debug, $"Couldn't download app header: {ex.Message}");
    }
  }
}
