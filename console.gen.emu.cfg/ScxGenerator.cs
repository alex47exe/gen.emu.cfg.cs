using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using common.utils;
using common.utils.Logging;
using gen.emu.types.Generators;
using gen.emu.types.Models;

namespace console.gen.emu.cfg;

public class ScxGenerator : IGenerator
{
  string baseFolder = string.Empty;

  public string GenerateVersion()
  {
    return typeof(ScxGenerator).Assembly?.GetName()?.Version?.ToString() ?? string.Empty;
  }

  public string GenerateHelpPage()
  {
    return string.Empty;
  }

  public Task ParseArgs(IEnumerable<string> args)
  {
    return Task.CompletedTask;
  }

  public Task Setup(string basepath)
  {
    baseFolder = basepath;
    return Task.CompletedTask;
  }

  public async Task Generate(AppInfoModel appInfoModel)
  {
    if (!ToolArgs.Instance.GetOptions.DownloadScx)
    {
      return;
    }

    await ScxDownloader.DownloadAsync(baseFolder, appInfoModel.AppId).ConfigureAwait(false);
  }

  public Task Cleanup()
  {
    baseFolder = string.Empty;
    return Task.CompletedTask;
  }
}

public static class ScxDownloader
{
  static readonly string[] NonSeriesMarkers =
  [
    ">Note<", ">Trading Cards<", ">Foil Trading Cards<", ">Booster Pack<", ">Badges<",
    ">Foil Badges<", ">Emoticons<", ">Backgrounds<", ">Animated Stickers<",
    ">Animated Backgrounds<", ">Animated Mini Backgrounds<", ">Avatar Frames<",
    ">Animated Avatars<", ">Startup Movie<", ">Profiles<",
  ];

  static string Substring(string text, string start, string end)
  {
    int startIdx = text.IndexOf(start, StringComparison.Ordinal);
    if (startIdx < 0)
    {
      return string.Empty;
    }
    startIdx += start.Length;
    int endIdx = text.IndexOf(end, startIdx, StringComparison.Ordinal);
    if (endIdx < 0)
    {
      return string.Empty;
    }
    return text[startIdx..endIdx];
  }

  static string ParseNumber(string number)
  {
    return int.TryParse(number, out var value) && value <= 9 ? $"0{number}" : number;
  }

  static string SafeName(string name)
  {
    return Utils.CreateSafeName(HtmlDecode(name)).Trim('"');
  }

  static string HtmlDecode(string text)
  {
    return WebUtility.HtmlDecode(text)
      .Replace("&apos;", "'")
      .Replace("&quot;", "\"")
      .Replace("&nbsp;", " ")
      .Replace("&amp;", "&");
  }

  static string SeriesFile(string appScxDir, string seriesSafe, string appid, string suffix)
  {
    return Path.Combine(appScxDir, $"{appid}_{suffix}.txt");
  }

  static void AppendIniLine(string appScxDir, string seriesSafe, string section, string fileName, string key, string value)
  {
    var seriesDir = Path.Combine(appScxDir, seriesSafe);
    Directory.CreateDirectory(seriesDir);
    var path = Path.Combine(seriesDir, fileName);
    if (!File.Exists(path))
    {
      File.WriteAllText(path, $"[{section}]\n", Utils.Utf8EncodingNoBom);
    }

    var line = $"{key}={value.Replace("\r", " ").Replace("\n", " ")}\n";
    File.AppendAllText(path, line, Utils.Utf8EncodingNoBom);
  }

  static string DownloadDir(string appScxDir, string seriesSafe)
  {
    return Path.Combine(appScxDir, $"{seriesSafe} _Download");
  }

  static async Task DownloadFileAsync(HttpClient http, string url, string filepath)
  {
    if (string.IsNullOrWhiteSpace(url))
    {
      return;
    }

    try
    {
      var bytes = await http.GetByteArrayAsync(url).ConfigureAwait(false);
      Directory.CreateDirectory(Path.GetDirectoryName(filepath)!);
      await File.WriteAllBytesAsync(filepath, bytes).ConfigureAwait(false);
    }
    catch (Exception ex)
    {
      Log.Instance.Write(Log.Kind.Warning, $"Error downloading SCX file '{url}': {ex.Message}");
    }
  }

  static string NumberedPath(string folder, string number, string nameSafe, string suffix, string extension)
  {
    return Path.Combine(folder, $"{ParseNumber(number)}. {nameSafe}{suffix}{extension}");
  }

  public static async Task DownloadAsync(string baseOutDir, uint appid)
  {
    var appScxDir = Path.Combine(baseOutDir, "steam_misc", "app_scx");
    Directory.CreateDirectory(appScxDir);

    using var http = new HttpClient
    {
      Timeout = TimeSpan.FromSeconds(60),
    };
    http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Mozilla/5.0");

    var marketUrl = $"https://www.steamcardexchange.net/index.php?gamepage-appid-{appid}";
    string html;
    try
    {
      html = await http.GetStringAsync(marketUrl).ConfigureAwait(false);
    }
    catch (Exception ex)
    {
      Log.Instance.Write(Log.Kind.Warning, $"Couldn't retrieve SCX content for appid {appid}: {ex.Message}");
      return;
    }

    var htmlPath = Path.Combine(appScxDir, "app_scx.txt");
    await File.WriteAllTextAsync(htmlPath, html, Utils.Utf8EncodingNoBom).ConfigureAwait(false);

    var lines = html.Replace("\r\n", "\n").Split('\n');
    if (lines.Any(line => line.Contains("Game not found", StringComparison.Ordinal)))
    {
      Directory.Delete(appScxDir, recursive: true);
      Log.Instance.Write(Log.Kind.Warning, $"No SCX content found for appid {appid}");
      return;
    }

    string seriesName = string.Empty;
    string seriesHash = string.Empty;
    string seriesSafe = string.Empty;
    string section = string.Empty;
    int cardBgCount = 0;
    int cardBgMax = 0;
    string cardNameSafe = string.Empty;
    int foilBgCount = 0;
    int foilBgMax = 0;
    string foilNameSafe = string.Empty;
    int badgeCount = 0;
    int foilBadgeCount = 0;
    int emoticonLargeCount = 0;
    int emoticonSmallCount = 0;
    int stickerAnimCount = 0;
    int stickerStaticCount = 0;
    int animBgCount = 0;
    int animMiniBgCount = 0;
    int avatarFrameCount = 0;
    int avatarFrameStaticCount = 0;
    int animAvatarCount = 0;
    int animAvatarStaticCount = 0;
    int profileCount = 0;

    var seriesNames = new List<string>();
    var lastUpdateLines = new List<string>();

    foreach (var line in lines)
    {
      if (line.Contains("class=\"tracking-wider font-league-gothic\"", StringComparison.Ordinal) &&
        line.Contains("<a href=\"", StringComparison.Ordinal))
      {
        var href = Substring(line, "<a href=\"", "\">");
        var name = Substring(line, $"<a href=\"{href}\">", "</a>");
        if (!string.IsNullOrEmpty(href) && NonSeriesMarkers.All(marker => !line.Contains(marker, StringComparison.Ordinal)))
        {
          seriesHash = href;
          seriesName = HtmlDecode(name);
          seriesSafe = Utils.CreateSafeName(seriesName);
          if (!string.IsNullOrEmpty(seriesSafe))
          {
            var seriesDir = Path.Combine(appScxDir, seriesSafe);
            if (!Directory.Exists(seriesDir))
            {
              Directory.CreateDirectory(seriesDir);
              if (!seriesNames.Contains(seriesSafe))
              {
                seriesNames.Add(seriesSafe);
                File.AppendAllText(SeriesFile(appScxDir, seriesSafe, appid.ToString(), "s"), seriesSafe + "\n", Utils.Utf8EncodingNoBom);
              }
            }
          }
        }
      }

      if (line.Contains("Last update:", StringComparison.Ordinal))
      {
        var update = Substring(line, ">Last update: ", " - ");
        if (!string.IsNullOrEmpty(update) && !lastUpdateLines.Contains(update))
        {
          lastUpdateLines.Add(update);
          File.AppendAllText(SeriesFile(appScxDir, seriesSafe, appid.ToString(), "u"), update.Trim() + "\n", Utils.Utf8EncodingNoBom);
        }
      }

      if (string.IsNullOrEmpty(seriesSafe) || string.IsNullOrEmpty(seriesHash))
      {
        continue;
      }

      void SetSection(string marker, string sectionName)
      {
        if (line.Contains($"<a href=\"{seriesHash}-{marker}\">", StringComparison.Ordinal))
        {
          section = sectionName;
        }
      }

      SetSection("cards", "Trading Cards");
      SetSection("foilcards", "Foil Trading Cards");
      SetSection("booster", "Booster Pack");
      SetSection("badges", "Badges");
      SetSection("foilbadges", "Foil Badges");
      SetSection("emoticons", "Emoticons");
      SetSection("backgrounds", "Backgrounds");
      SetSection("animatedstickers", "Animated Stickers");
      SetSection("animatedbackgrounds", "Animated Backgrounds");
      SetSection("animatedminibackgrounds", "Animated Mini Backgrounds");
      SetSection("avatarframes", "Avatar Frames");
      SetSection("avataranimated", "Animated Avatars");
      SetSection("profiles", "Profiles");

      if (line.Contains($"<a href=\"{seriesHash}-cards\">", StringComparison.Ordinal))
      {
        cardBgCount = 0;
        cardBgMax = 0;
      }
      else if (line.Contains($"<a href=\"{seriesHash}-foilcards\">", StringComparison.Ordinal))
      {
        foilBgCount = 0;
        foilBgMax = 0;
      }
      else if (line.Contains($"<a href=\"{seriesHash}-badges\">", StringComparison.Ordinal))
      {
        badgeCount = 0;
      }
      else if (line.Contains($"<a href=\"{seriesHash}-foilbadges\">", StringComparison.Ordinal))
      {
        foilBadgeCount = 0;
      }
      else if (line.Contains($"<a href=\"{seriesHash}-emoticons\">", StringComparison.Ordinal))
      {
        emoticonLargeCount = 0;
        emoticonSmallCount = 0;
      }
      else if (line.Contains($"<a href=\"{seriesHash}-animatedstickers\">", StringComparison.Ordinal))
      {
        stickerAnimCount = 0;
        stickerStaticCount = 0;
      }
      else if (line.Contains($"<a href=\"{seriesHash}-animatedbackgrounds\">", StringComparison.Ordinal))
      {
        animBgCount = 0;
      }
      else if (line.Contains($"<a href=\"{seriesHash}-animatedminibackgrounds\">", StringComparison.Ordinal))
      {
        animMiniBgCount = 0;
      }
      else if (line.Contains($"<a href=\"{seriesHash}-avatarframes\">", StringComparison.Ordinal))
      {
        avatarFrameCount = 0;
        avatarFrameStaticCount = 0;
      }
      else if (line.Contains($"<a href=\"{seriesHash}-avataranimated\">", StringComparison.Ordinal))
      {
        animAvatarCount = 0;
        animAvatarStaticCount = 0;
      }
      else if (line.Contains($"<a href=\"{seriesHash}-profiles\">", StringComparison.Ordinal))
      {
        profileCount = 0;
      }

      var downloadRoot = DownloadDir(appScxDir, seriesSafe);

      switch (section)
      {
        case "Trading Cards":
        {
          if (line.Contains("data-gallery-type=\"cards\"", StringComparison.Ordinal))
          {
            var link = Substring(line, "<img loading=\"lazy\" src=\"", "\" ");
            var number = Substring(line, " - Card ", " of ");
            var count = Substring(line, $" - Card {number} of ", " - ");
            var name = Substring(line, $" - Card {number} of {count} - ", "\" data-gallery-desc=");
            if (string.IsNullOrEmpty(number))
            {
              break;
            }
            cardNameSafe = SafeName(name);
            if (int.TryParse(count, out var max))
            {
              cardBgMax = max;
            }
            AppendIniLine(appScxDir, seriesSafe, "trading_cards", "app_trading_cards.ini", $"card{ParseNumber(number)}_name", name);
            AppendIniLine(appScxDir, seriesSafe, "trading_cards", "app_trading_cards.ini", $"card{ParseNumber(number)}_small_png", link);
            await DownloadFileAsync(http, link, NumberedPath(Path.Combine(downloadRoot, "Trading Cards"), number, cardNameSafe, " _", ".png")).ConfigureAwait(false);
          }
          else if (line.Contains(">Wallpaper<", StringComparison.Ordinal) && cardBgCount < cardBgMax)
          {
            cardBgCount++;
            var link = Substring(line, "<a href=\"", "\" ");
            if (!string.IsNullOrEmpty(link))
            {
              AppendIniLine(appScxDir, seriesSafe, "trading_cards", "app_trading_cards.ini", $"card{ParseNumber(cardBgCount.ToString())}_large_jpg", link);
              await DownloadFileAsync(http, link, NumberedPath(Path.Combine(downloadRoot, "Trading Cards"), cardBgCount.ToString(), cardNameSafe, " _wall", ".jpg")).ConfigureAwait(false);
            }
          }
          break;
        }
        case "Foil Trading Cards":
        {
          if (line.Contains("data-gallery-type=\"foil-cards\"", StringComparison.Ordinal))
          {
            var link = Substring(line, "<img loading=\"lazy\" src=\"", "\" ");
            var number = Substring(line, " - Card ", " of ");
            var count = Substring(line, $" - Card {number} of ", " - ");
            var name = Substring(line, $" - Card {number} of {count} - ", "\" data-gallery-desc=");
            if (string.IsNullOrEmpty(number))
            {
              break;
            }
            foilNameSafe = SafeName(name);
            if (int.TryParse(count, out var max))
            {
              foilBgMax = max;
            }
            AppendIniLine(appScxDir, seriesSafe, "trading_cards_foil", "app_trading_cards_foil.ini", $"card{ParseNumber(number)}_foil_name", name);
            AppendIniLine(appScxDir, seriesSafe, "trading_cards_foil", "app_trading_cards_foil.ini", $"card{ParseNumber(number)}_foil_small_png", link);
            await DownloadFileAsync(http, link, NumberedPath(Path.Combine(downloadRoot, "Trading Cards", "foil"), number, foilNameSafe, " _foil", ".png")).ConfigureAwait(false);
          }
          else if (line.Contains(">Wallpaper<", StringComparison.Ordinal) && foilBgCount < foilBgMax)
          {
            foilBgCount++;
            var link = Substring(line, "<a href=\"", "\" ");
            if (!string.IsNullOrEmpty(link))
            {
              AppendIniLine(appScxDir, seriesSafe, "trading_cards_foil", "app_trading_cards_foil.ini", $"card{ParseNumber(foilBgCount.ToString())}_foil_large_jpg", link);
              await DownloadFileAsync(http, link, NumberedPath(Path.Combine(downloadRoot, "Trading Cards", "foil"), foilBgCount.ToString(), foilNameSafe, " _foil_wall", ".jpg")).ConfigureAwait(false);
            }
          }
          break;
        }
        case "Backgrounds":
        {
          if (line.Contains("data-gallery-type=\"backgrounds\"", StringComparison.Ordinal))
          {
            var large = Substring(line, "<img loading=\"lazy\" src=\"", "?size=");
            var small = Substring(line, "<img loading=\"lazy\" src=\"", "\" ");
            var number = Substring(line, " - Background ", " of ");
            var count = Substring(line, $" - Background {number} of ", " - ");
            var name = Substring(line, $" - Background {number} of {count} - ", "\" data-gallery-type=");
            if (string.IsNullOrEmpty(number))
            {
              break;
            }
            var safe = SafeName(name);
            AppendIniLine(appScxDir, seriesSafe, "backgrounds", "app_backgrounds.ini", $"background{ParseNumber(number)}_name", name);
            AppendIniLine(appScxDir, seriesSafe, "backgrounds", "app_backgrounds.ini", $"background{ParseNumber(number)}_large_jpg", large);
            AppendIniLine(appScxDir, seriesSafe, "backgrounds", "app_backgrounds.ini", $"background{ParseNumber(number)}_small_jpg", small);
            await DownloadFileAsync(http, large, NumberedPath(Path.Combine(downloadRoot, "Backgrounds"), number, safe, " _", ".jpg")).ConfigureAwait(false);
            await DownloadFileAsync(http, small, NumberedPath(Path.Combine(downloadRoot, "Backgrounds", "thumbs"), number, safe, " _small", ".jpg")).ConfigureAwait(false);
          }
          break;
        }
        case "Badges":
        {
          if (line.Contains("class=\"sm:h-[80px]\"", StringComparison.Ordinal))
          {
            var link = Substring(line, "<img loading=\"lazy\" src=\"", "\"");
            var name = Substring(line, $"alt=\"{seriesName} - ", "\">");
            badgeCount++;
            var safe = SafeName(name);
            AppendIniLine(appScxDir, seriesSafe, "badges", "app_badges.ini", $"badge{ParseNumber(badgeCount.ToString())}_name", name);
            AppendIniLine(appScxDir, seriesSafe, "badges", "app_badges.ini", $"badge{ParseNumber(badgeCount.ToString())}_png", link);
            await DownloadFileAsync(http, link, NumberedPath(Path.Combine(downloadRoot, "Badges"), badgeCount.ToString(), safe, " _", ".png")).ConfigureAwait(false);
          }
          break;
        }
        case "Foil Badges":
        {
          if (line.Contains("class=\"sm:h-[80px]\"", StringComparison.Ordinal))
          {
            var link = Substring(line, "<img loading=\"lazy\" src=\"", "\"");
            var name = Substring(line, $"alt=\"{seriesName} - ", "\">");
            foilBadgeCount++;
            var safe = SafeName(name);
            AppendIniLine(appScxDir, seriesSafe, "badges_foil", "app_badges_foil.ini", $"badge{ParseNumber(foilBadgeCount.ToString())}_foil_name", name);
            AppendIniLine(appScxDir, seriesSafe, "badges_foil", "app_badges_foil.ini", $"badge{ParseNumber(foilBadgeCount.ToString())}_foil_png", link);
            await DownloadFileAsync(http, link, NumberedPath(Path.Combine(downloadRoot, "Badges", "foil"), foilBadgeCount.ToString(), safe, " _foil", ".png")).ConfigureAwait(false);
          }
          break;
        }
        case "Emoticons":
        {
          if (line.Contains("class=\"sm:h-[54px]\"", StringComparison.Ordinal))
          {
            var link = Substring(line, "<img loading=\"lazy\" src=\"", "\"");
            var name = Substring(line, "alt=\":", ":\"");
            emoticonLargeCount++;
            var safe = SafeName(name);
            AppendIniLine(appScxDir, seriesSafe, "emoticons", "app_emoticons.ini", $"emoticon{ParseNumber(emoticonLargeCount.ToString())}_name", name);
            AppendIniLine(appScxDir, seriesSafe, "emoticons", "app_emoticons.ini", $"emoticon{ParseNumber(emoticonLargeCount.ToString())}_large_png", link);
            await DownloadFileAsync(http, link, NumberedPath(Path.Combine(downloadRoot, "Emoticons"), emoticonLargeCount.ToString(), safe, " _", ".png")).ConfigureAwait(false);
          }
          if (line.Contains("class=\"h-[18px]\"", StringComparison.Ordinal))
          {
            var link = Substring(line, "<img loading=\"lazy\" src=\"", "\"");
            var name = Substring(line, "alt=\":", ": Chat Preview\"");
            emoticonSmallCount++;
            var safe = SafeName(name);
            AppendIniLine(appScxDir, seriesSafe, "emoticons", "app_emoticons.ini", $"emoticon{ParseNumber(emoticonSmallCount.ToString())}_small_png", link);
            await DownloadFileAsync(http, link, NumberedPath(Path.Combine(downloadRoot, "Emoticons", "thumbs"), emoticonSmallCount.ToString(), safe, " _small", ".png")).ConfigureAwait(false);
          }
          break;
        }
        case "Animated Stickers":
        {
          if (line.Contains("Animated\" class=", StringComparison.Ordinal))
          {
            var link = Substring(line, "<img loading=\"lazy\" src=\"", "\"");
            var name = Substring(line, "alt=\"", " Animated\"");
            stickerAnimCount++;
            var safe = SafeName(name);
            AppendIniLine(appScxDir, seriesSafe, "animated_stickers", "app_animated_stickers.ini", $"sticker{ParseNumber(stickerAnimCount.ToString())}_name", name);
            AppendIniLine(appScxDir, seriesSafe, "animated_stickers", "app_animated_stickers.ini", $"sticker{ParseNumber(stickerAnimCount.ToString())}_anim_png", link);
            await DownloadFileAsync(http, link, NumberedPath(Path.Combine(downloadRoot, "Animated Stickers"), stickerAnimCount.ToString(), safe, " _", ".png")).ConfigureAwait(false);
          }
          else if (line.Contains("Static\" class=", StringComparison.Ordinal))
          {
            var link = Substring(line, "<img loading=\"lazy\" src=\"", "\"");
            var name = Substring(line, "alt=\"", " Static\"");
            stickerStaticCount++;
            var safe = SafeName(name);
            AppendIniLine(appScxDir, seriesSafe, "animated_stickers", "app_animated_stickers.ini", $"sticker{ParseNumber(stickerStaticCount.ToString())}_static_png", link);
            await DownloadFileAsync(http, link, NumberedPath(Path.Combine(downloadRoot, "Animated Stickers", "static"), stickerStaticCount.ToString(), safe, " _static", ".png")).ConfigureAwait(false);
          }
          break;
        }
        case "Animated Backgrounds":
        {
          if (line.Contains("class=\"sm:h-[99px]", StringComparison.Ordinal))
          {
            animBgCount++;
            var name = Substring(line, "alt=\"", "\"");
            var large = Substring(line, "<img loading=\"lazy\" src=\"", "?size=300x180f\"");
            var small = Substring(line, "<img loading=\"lazy\" src=\"", "\"");
            var safe = SafeName(name);
            AppendIniLine(appScxDir, seriesSafe, "animated_backgrounds", "app_animated_backgrounds.ini", $"background{ParseNumber(animBgCount.ToString())}_name", name);
            AppendIniLine(appScxDir, seriesSafe, "animated_backgrounds", "app_animated_backgrounds.ini", $"background{ParseNumber(animBgCount.ToString())}_static_jpg", large);
            await DownloadFileAsync(http, large, NumberedPath(Path.Combine(downloadRoot, "Animated Backgrounds", "static"), animBgCount.ToString(), safe, " _static", ".jpg")).ConfigureAwait(false);
            await DownloadFileAsync(http, small, NumberedPath(Path.Combine(downloadRoot, "Animated Backgrounds", "thumbs"), animBgCount.ToString(), safe, " _small", ".jpg")).ConfigureAwait(false);
          }
          else if (line.Contains("type=\"video/webm\"", StringComparison.Ordinal))
          {
            var link = Substring(line, "<source src=\"", "\"");
            AppendIniLine(appScxDir, seriesSafe, "animated_backgrounds", "app_animated_backgrounds.ini", $"background{ParseNumber(animBgCount.ToString())}_anim_webm", link);
          }
          else if (line.Contains("type=\"video/mp4\"", StringComparison.Ordinal))
          {
            var link = Substring(line, "<source src=\"", "\"");
            AppendIniLine(appScxDir, seriesSafe, "animated_backgrounds", "app_animated_backgrounds.ini", $"background{ParseNumber(animBgCount.ToString())}_anim_mp4", link);
            await DownloadFileAsync(http, link, NumberedPath(Path.Combine(downloadRoot, "Animated Backgrounds"), animBgCount.ToString(), SafeName(seriesName), " _", ".mp4")).ConfigureAwait(false);
          }
          break;
        }
        case "Animated Mini Backgrounds":
        {
          if (line.Contains("class=\"sm:h-[148px]", StringComparison.Ordinal))
          {
            animMiniBgCount++;
            var name = Substring(line, "alt=\"", "\"");
            var large = Substring(line, "<img loading=\"lazy\" src=\"", "?size=280x250f\"");
            var small = Substring(line, "<img loading=\"lazy\" src=\"", "\"");
            var safe = SafeName(name);
            AppendIniLine(appScxDir, seriesSafe, "animated_mini_backgrounds", "app_animated_mini_backgrounds.ini", $"background{ParseNumber(animMiniBgCount.ToString())}_name", name);
            AppendIniLine(appScxDir, seriesSafe, "animated_mini_backgrounds", "app_animated_mini_backgrounds.ini", $"background{ParseNumber(animMiniBgCount.ToString())}_static_jpg", large);
            await DownloadFileAsync(http, large, NumberedPath(Path.Combine(downloadRoot, "Animated Mini Backgrounds", "static"), animMiniBgCount.ToString(), safe, " _static", ".jpg")).ConfigureAwait(false);
            await DownloadFileAsync(http, small, NumberedPath(Path.Combine(downloadRoot, "Animated Mini Backgrounds", "thumbs"), animMiniBgCount.ToString(), safe, " _small", ".jpg")).ConfigureAwait(false);
          }
          else if (line.Contains("type=\"video/webm\"", StringComparison.Ordinal))
          {
            var link = Substring(line, "<source src=\"", "\"");
            AppendIniLine(appScxDir, seriesSafe, "animated_mini_backgrounds", "app_animated_mini_backgrounds.ini", $"background{ParseNumber(animMiniBgCount.ToString())}_anim_webm", link);
          }
          else if (line.Contains("type=\"video/mp4\"", StringComparison.Ordinal))
          {
            var link = Substring(line, "<source src=\"", "\"");
            AppendIniLine(appScxDir, seriesSafe, "animated_mini_backgrounds", "app_animated_mini_backgrounds.ini", $"background{ParseNumber(animMiniBgCount.ToString())}_anim_mp4", link);
            await DownloadFileAsync(http, link, NumberedPath(Path.Combine(downloadRoot, "Animated Mini Backgrounds"), animMiniBgCount.ToString(), SafeName(seriesName), " _", ".mp4")).ConfigureAwait(false);
          }
          break;
        }
        case "Avatar Frames":
        {
          if (line.Contains(">Animation<", StringComparison.Ordinal))
          {
            avatarFrameCount++;
            var link = Substring(line, "<a href=\"", "\"");
            AppendIniLine(appScxDir, seriesSafe, "avatar_frames", "app_avatar_frames.ini", $"frame{ParseNumber(avatarFrameCount.ToString())}_anim_png", link);
            await DownloadFileAsync(http, link, NumberedPath(Path.Combine(downloadRoot, "Avatar Frames"), avatarFrameCount.ToString(), SafeName(seriesName), " _", ".png")).ConfigureAwait(false);
          }
          else if (line.Contains(">Static<", StringComparison.Ordinal))
          {
            avatarFrameStaticCount++;
            var link = Substring(line, "<a href=\"", "\"");
            AppendIniLine(appScxDir, seriesSafe, "avatar_frames", "app_avatar_frames.ini", $"frame{ParseNumber(avatarFrameStaticCount.ToString())}_static_png", link);
            await DownloadFileAsync(http, link, NumberedPath(Path.Combine(downloadRoot, "Avatar Frames", "static"), avatarFrameStaticCount.ToString(), SafeName(seriesName), " _static", ".png")).ConfigureAwait(false);
          }
          else if (line.Contains("class=\"text-sm text-center break-words\"", StringComparison.Ordinal))
          {
            var name = Substring(line, ">", "<");
            var safe = SafeName(name);
            AppendIniLine(appScxDir, seriesSafe, "avatar_frames", "app_avatar_frames.ini", $"frame{ParseNumber(avatarFrameCount.ToString())}_name", name);
            await DownloadFileAsync(http, Substring(line, "<a href=\"", "\""), NumberedPath(Path.Combine(downloadRoot, "Avatar Frames"), avatarFrameCount.ToString(), safe, " _", ".png")).ConfigureAwait(false);
          }
          break;
        }
        case "Animated Avatars":
        {
          if (line.Contains(">Animation<", StringComparison.Ordinal))
          {
            animAvatarCount++;
            var link = Substring(line, "<a href=\"", "\"");
            AppendIniLine(appScxDir, seriesSafe, "animated_avatars", "app_animated_avatars.ini", $"avatar{ParseNumber(animAvatarCount.ToString())}_anim_gif", link);
            await DownloadFileAsync(http, link, NumberedPath(Path.Combine(downloadRoot, "Animated Avatars"), animAvatarCount.ToString(), SafeName(seriesName), " _", ".gif")).ConfigureAwait(false);
          }
          else if (line.Contains(">Static<", StringComparison.Ordinal))
          {
            animAvatarStaticCount++;
            var link = Substring(line, "<a href=\"", "\"");
            AppendIniLine(appScxDir, seriesSafe, "animated_avatars", "app_animated_avatars.ini", $"avatar{ParseNumber(animAvatarStaticCount.ToString())}_static_jpg", link);
            await DownloadFileAsync(http, link, NumberedPath(Path.Combine(downloadRoot, "Animated Avatars", "static"), animAvatarStaticCount.ToString(), SafeName(seriesName), " _static", ".jpg")).ConfigureAwait(false);
          }
          else if (line.Contains("class=\"text-sm text-center break-words\"", StringComparison.Ordinal))
          {
            var name = Substring(line, ">", "<");
            var safe = SafeName(name);
            AppendIniLine(appScxDir, seriesSafe, "animated_avatars", "app_animated_avatars.ini", $"avatar{ParseNumber(animAvatarCount.ToString())}_name", name);
            await DownloadFileAsync(http, Substring(line, "<a href=\"", "\""), NumberedPath(Path.Combine(downloadRoot, "Animated Avatars"), animAvatarCount.ToString(), safe, " _", ".gif")).ConfigureAwait(false);
          }
          break;
        }
        case "Profiles":
        {
          if (line.Contains("class=\"sm:h-[166px]", StringComparison.Ordinal))
          {
            profileCount++;
            var link = Substring(line, "src=\"", "\"");
            var name = Substring(line, "alt=\"", "\"");
            var safe = SafeName(name);
            AppendIniLine(appScxDir, seriesSafe, "profiles", "app_profiles.ini", $"profile{ParseNumber(profileCount.ToString())}_name", name);
            AppendIniLine(appScxDir, seriesSafe, "profiles", "app_profiles.ini", $"profile{ParseNumber(profileCount.ToString())}_jpg", link);
            await DownloadFileAsync(http, link, NumberedPath(Path.Combine(downloadRoot, "Profiles"), profileCount.ToString(), safe, " _", ".jpg")).ConfigureAwait(false);
          }
          else if (line.Contains(">Preview<", StringComparison.Ordinal))
          {
            var link = Substring(line, "<a href=\"", "\"");
            AppendIniLine(appScxDir, seriesSafe, "profiles", "app_profiles.ini", $"profile{ParseNumber(profileCount.ToString())}_preview", link);
          }
          break;
        }
      }
    }

    if (File.Exists(htmlPath))
    {
      File.Delete(htmlPath);
    }

    foreach (var name in seriesNames.Distinct())
    {
      var seriesDir = Path.Combine(appScxDir, name);
      if (!Directory.Exists(seriesDir) || !Directory.GetFileSystemEntries(seriesDir).Any())
      {
        continue;
      }

      var zipPath = Path.Combine(appScxDir, $"{name}.zip");
      if (File.Exists(zipPath))
      {
        File.Delete(zipPath);
      }
      ZipFile.CreateFromDirectory(seriesDir, zipPath);
      Directory.Delete(seriesDir, recursive: true);

      var downloadDir = Path.Combine(appScxDir, $"{name} _Download");
      if (Directory.Exists(downloadDir))
      {
        Directory.Move(downloadDir, seriesDir);
      }
      else
      {
        Directory.CreateDirectory(seriesDir);
      }
      File.Move(zipPath, Path.Combine(seriesDir, $"{name}.zip"));
    }

    Log.Instance.Write(Log.Kind.Success, $"Downloaded SCX content for appid {appid}");
  }
}
