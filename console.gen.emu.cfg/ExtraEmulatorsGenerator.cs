using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using common.utils;
using common.utils.Logging;
using gen.emu.types.Generators;
using gen.emu.types.Models;
using gen.emu.types.Models.StatsAndAchievements;

namespace console.gen.emu.cfg;

public class ExtraEmulatorsGenerator : IGenerator
{
  AppInfoModel appInfoModel = default!;

  string baseFolder = string.Empty;
  string settingsFolder = string.Empty;
  string accountName = "gse_user";
  string accountSteamId = "76561197960287930";
  string language = "english";
  string country = "US";

  public string GenerateVersion()
  {
    return typeof(ExtraEmulatorsGenerator).Assembly?.GetName()?.Version?.ToString() ?? string.Empty;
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
    settingsFolder = Path.Combine(baseFolder, "steam_settings");

    var userIni = Path.Combine(settingsFolder, "configs.user.ini");
    accountName = IniFile.GetValue(userIni, "user::general", "account_name") ?? accountName;
    accountSteamId = IniFile.GetValue(userIni, "user::general", "account_steamid") ?? accountSteamId;
    language = IniFile.GetValue(userIni, "user::general", "language") ?? language;
    country = IniFile.GetValue(userIni, "user::general", "ip_country") ?? country;
    if (string.IsNullOrWhiteSpace(country))
    {
      country = "US";
    }

    if (string.IsNullOrWhiteSpace(accountName))
    {
      accountName = "gse_user";
    }
    if (string.IsNullOrWhiteSpace(language))
    {
      language = "english";
    }

    return Task.CompletedTask;
  }

  public Task Generate(AppInfoModel appInfoModel)
  {
    this.appInfoModel = appInfoModel;
    var opts = ToolArgs.Instance.GetOptions;

    bool all = opts.GenerateAllEmulators;
    bool cdxApi = all || opts.GenerateCodex || opts.GenerateCodexAll;
    bool cdxSc = all || opts.GenerateCodexSteamClient || opts.GenerateCodexAll;
    bool rneRegular = all || opts.GenerateRune || opts.GenerateRuneAll;
    bool rneSteak = all || opts.GenerateRuneSteakClient || opts.GenerateRuneAll;
    bool rneSc = all || opts.GenerateRuneSteamClient || opts.GenerateRuneAll;
    bool tenoke = all || opts.GenerateTenoke;
    bool onlinefix = all || opts.GenerateOnlineFix;
    bool ali213 = all || opts.GenerateAli213;
    bool creamapi = all || opts.GenerateCreamApi;
    bool smokeapi = all || opts.GenerateSmokeApi || opts.GenerateSmokeAll;
    bool smoke = all || opts.GenerateSmoke || opts.GenerateSmokeAll;

    if (!(cdxApi || cdxSc || rneRegular || rneSteak || rneSc || tenoke ||
      onlinefix || ali213 || creamapi || smokeapi || smoke))
    {
      return Task.CompletedTask;
    }

    uint steam32 = GetSteam32Id(accountSteamId);
    var dlcs = appInfoModel.Dlcs
      .Where(d => d.Key != 0 && !string.IsNullOrWhiteSpace(d.Value.NameInStore))
      .OrderBy(d => d.Key)
      .Select(d => (d.Key, d.Value.NameInStore))
      .ToList();
    var achs = appInfoModel.StatsAndAchievements.Achievements;

    if (cdxApi)
    {
      GenerateCodex(profileSteamClient: false, steam32, dlcs, achs);
    }
    if (cdxSc)
    {
      GenerateCodex(profileSteamClient: true, steam32, dlcs, achs);
    }
    if (rneRegular)
    {
      GenerateRune("regular", steam32, dlcs, achs);
    }
    if (rneSteak)
    {
      GenerateRune("steakclient", steam32, dlcs, achs);
    }
    if (rneSc)
    {
      GenerateRune("steamclient", steam32, dlcs, achs);
    }
    if (tenoke)
    {
      GenerateTenoke(steam32, dlcs, achs);
    }
    if (onlinefix)
    {
      GenerateOnlineFix(dlcs, achs);
    }
    if (ali213)
    {
      GenerateAli213(dlcs);
    }
    if (creamapi)
    {
      GenerateCreamApi(dlcs);
    }
    if (smokeapi)
    {
      GenerateSmokeApi(dlcs);
    }
    if (smoke)
    {
      GenerateSmoke(dlcs);
    }

    return Task.CompletedTask;
  }

  public Task Cleanup()
  {
    appInfoModel = null!;
    baseFolder = string.Empty;
    settingsFolder = string.Empty;
    accountName = "gse_user";
    accountSteamId = "76561197960287930";
    language = "english";
    country = "US";
    return Task.CompletedTask;
  }

  static uint GetSteam32Id(string steamId)
  {
    if (!ulong.TryParse(steamId.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
    {
      return 0;
    }

    if (id >= 0x0110000100000000UL)
    {
      id -= 0x0110000100000000UL;
    }

    return (uint)id;
  }

  static string CrackHash(string value)
  {
    var hash = MD5.HashData(Encoding.UTF8.GetBytes(value));
    return Convert.ToHexString(hash).ToLowerInvariant()[..16];
  }

  static string CrackEntries(string emulator, params string[] filenames)
  {
    var emulatorHash = CrackHash(emulator);
    return string.Join("\n", filenames.Select(file => $"{CrackHash(file)}={emulatorHash}"));
  }

  static string CleanLine(string value)
  {
    return value.Replace("\r", " ").Replace("\n", " ").Trim();
  }

  static string Quote(string value)
  {
    var text = CleanLine(value)
      .Replace("\\", "\\\\")
      .Replace("\"", "\\\"");
    return $"\"{text}\"";
  }

  static string ZonQuote(string value)
  {
    var text = CleanLine(value)
      .Replace("\\", "\\\\")
      .Replace("\"", "\\\"")
      .Replace("\t", "\\t");
    return $"\"{text}\"";
  }

  static string FormatSteamValue(string value)
  {
    return CleanLine(value);
  }

  static string LoadTemplate(string name)
  {
    var path = Path.Combine(AppContext.BaseDirectory, "ExtraEmulatorTemplates", name);
    if (!File.Exists(path))
    {
      throw new FileNotFoundException($"Missing extra emulator template '{path}'");
    }

    return File.ReadAllText(path, Utils.Utf8EncodingNoBom).Replace("\r\n", "\n");
  }

  static void WriteText(string path, string content)
  {
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, content.Replace("\r\n", "\n"), Utils.Utf8EncodingNoBom);
  }

  static string IconPath(string rawName, string fallback)
  {
    var name = rawName.Trim().Replace('\\', '/');
    if (name.StartsWith("img/", StringComparison.OrdinalIgnoreCase))
    {
      name = name[4..];
    }

    if (string.IsNullOrEmpty(name))
    {
      name = fallback;
    }

    return $@"steam_settings\img\{name}";
  }

  IEnumerable<string> BuildAchievementIconLines(IReadOnlyList<AchievementModel> achs)
  {
    foreach (var ach in achs)
    {
      var unlocked = IconPath(ach.IconUnlocked.NameOnDisk.Length > 0 ? ach.IconUnlocked.NameOnDisk : ach.IconUnlocked.Name, "steam_default_icon_unlocked.jpg");
      var locked = IconPath(ach.IconLocked.NameOnDisk.Length > 0 ? ach.IconLocked.NameOnDisk : ach.IconLocked.Name, "steam_default_icon_locked.jpg");
      yield return $"{ach.InternalName} Achieved={unlocked}";
      yield return $"{ach.InternalName} Unachieved={locked}";
    }
  }

  IEnumerable<string> BuildDlcLines(IReadOnlyList<(uint Id, string Name)> dlcs)
  {
    foreach (var dlc in dlcs)
    {
      yield return $"{dlc.Id.ToString(CultureInfo.InvariantCulture)}={CleanLine(dlc.Name)}";
    }
  }

  void GenerateCodex(
    bool profileSteamClient,
    uint steam32,
    IReadOnlyList<(uint Id, string Name)> dlcs,
    IReadOnlyList<AchievementModel> achs)
  {
    var relativePath = profileSteamClient
      ? Path.Combine("steam_misc", "extra_crk", "CODEX", "SteamClient", "steam_emu.ini")
      : Path.Combine("steam_misc", "extra_crk", "CODEX", "steam_emu.ini");
    var outputPath = Path.Combine(baseFolder, relativePath);

    Log.Instance.Write(Log.Kind.Info, $"Generating {(profileSteamClient ? "CODEX SteamClient" : "CODEX API-only")} config");
    var template = LoadTemplate(profileSteamClient ? "codex_steamclient.ini" : "codex_api.ini");
    var content = template
      .Replace("{cdx_id}", appInfoModel.AppId.ToString(CultureInfo.InvariantCulture))
      .Replace("{cdx_accountid}", steam32.ToString(CultureInfo.InvariantCulture))
      .Replace("{cdx_username}", CleanLine(accountName))
      .Replace("{cdx_language}", CleanLine(language))
      .Replace("{cdx_dlc_list}", string.Join("\n", BuildDlcLines(dlcs)))
      .Replace("{cdx_ach_list}", string.Join("\n", BuildAchievementIconLines(achs)))
      .Replace("{cdx_crack_list}", CrackEntries("CODEX", "steam_emu.ini", "steam_api.cdx", "steam_api64.cdx"));

    WriteText(outputPath, content);
  }

  void GenerateRune(
    string profile,
    uint steam32,
    IReadOnlyList<(uint Id, string Name)> dlcs,
    IReadOnlyList<AchievementModel> achs)
  {
    string relativePath = profile switch
    {
      "steakclient" => Path.Combine("steam_misc", "extra_crk", "RUNE", "Steakclient", "steak_emu.ini"),
      "steamclient" => Path.Combine("steam_misc", "extra_crk", "RUNE", "SteamClient", "steam_emu.ini"),
      _ => Path.Combine("steam_misc", "extra_crk", "RUNE", "steam_emu.ini"),
    };
    var outputPath = Path.Combine(baseFolder, relativePath);

    Log.Instance.Write(Log.Kind.Info, $"Generating RUNE {profile} config");
    var template = LoadTemplate("rune.ini");
    var content = template
      .Replace("{rne_id}", appInfoModel.AppId.ToString(CultureInfo.InvariantCulture))
      .Replace("{rne_accountid}", steam32.ToString(CultureInfo.InvariantCulture))
      .Replace("{rne_username}", CleanLine(accountName))
      .Replace("{rne_language}", CleanLine(language))
      .Replace("{rne_dlc_list}", string.Join("\n", BuildDlcLines(dlcs)))
      .Replace("{rne_ach_list}", string.Join("\n", BuildAchievementIconLines(achs)))
      .Replace("{rne_crack_list}", CrackEntries("RUNE", "steam_emu.ini", "steam_api.rne", "steam_api64.rne", "steam_api.cdx", "steam_api64.cdx"));

    WriteText(outputPath, content);
  }

  static List<string> LocalizedLines(JsonNode? values, string defaultLanguage)
  {
    List<string> lines = [];
    if (values is null)
    {
      return lines;
    }

    if (values is JsonObject obj)
    {
      foreach (var (languageKey, textNode) in obj)
      {
        var key = CleanLine(languageKey);
        var text = textNode?.ToString() ?? string.Empty;
        if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(text))
        {
          continue;
        }
        lines.Add($"{key} = {Quote(text)}");
      }
      return lines;
    }

    var single = values.ToString();
    if (!string.IsNullOrEmpty(single))
    {
      lines.Add($"{CleanLine(defaultLanguage)} = {Quote(single)}");
    }
    return lines;
  }

  void GenerateTenoke(uint steam32, IReadOnlyList<(uint Id, string Name)> dlcs, IReadOnlyList<AchievementModel> achs)
  {
    var outputPath = Path.Combine(baseFolder, "steam_misc", "extra_crk", "TENOKE", "tenoke.ini");
    Log.Instance.Write(Log.Kind.Info, "Generating TENOKE config");

    List<string> lines =
    [
      "[TENOKE]",
      $"id = {appInfoModel.AppId}",
      $"user = {Quote(accountName)}",
      $"account = 0x{steam32:x}",
      "universe = 1",
      "account_type = 1",
      $"language = {Quote(language)}",
      $"country = {Quote(country)}",
      "overlay = false",
      "",
      "[DLC]",
    ];

    foreach (var dlc in dlcs)
    {
      lines.Add($"{dlc.Id} = {Quote(dlc.Name)}");
    }
    lines.Add("");

    var validAchs = achs.Where(a => !string.IsNullOrWhiteSpace(a.InternalName)).ToList();
    foreach (var ach in validAchs)
    {
      lines.Add($"[ACHIEVEMENTS.{ach.InternalName.Trim()}]");
      if (!string.IsNullOrEmpty(ach.IconUnlocked.Name))
      {
        lines.Add($"icon = {Quote(ach.IconUnlocked.Name)}");
      }
      if (!string.IsNullOrEmpty(ach.IconLocked.Name))
      {
        lines.Add($"icon_gray = {Quote(ach.IconLocked.Name)}");
      }
      lines.Add($"hidden = \"{(ach.IsHidden ? 1 : 0)}\"");
      lines.Add("");
    }

    foreach (var ach in validAchs)
    {
      var apiName = ach.InternalName.Trim();
      var nameLines = LocalizedLines(ach.FriendlyNameTranslations, language);
      if (nameLines.Count > 0)
      {
        lines.Add($"[ACHIEVEMENTS.{apiName}.name]");
        lines.AddRange(nameLines);
        lines.Add("");
      }

      var descLines = LocalizedLines(ach.DescriptionTranslations, language);
      if (descLines.Count > 0)
      {
        lines.Add($"[ACHIEVEMENTS.{apiName}.desc]");
        lines.AddRange(descLines);
        lines.Add("");
      }
    }

    WriteText(outputPath, string.Join("\n", lines).TrimEnd() + "\n");
  }

  string LocalizedValue(JsonNode? value)
  {
    if (value is null)
    {
      return string.Empty;
    }

    if (value is not JsonObject obj)
    {
      return CleanLine(value.ToString());
    }

    var lookup = obj
      .GroupBy(kv => CleanLine(kv.Key).ToLowerInvariant())
      .ToDictionary(g => g.Key, g => g.First().Value?.ToString() ?? string.Empty);
    foreach (var candidate in new[] { CleanLine(language).ToLowerInvariant(), "english", "en" })
    {
      if (candidate.Length > 0 && lookup.TryGetValue(candidate, out var found))
      {
        return CleanLine(found);
      }
    }

    return lookup.Count > 0 ? CleanLine(lookup.Values.First()) : string.Empty;
  }

  void GenerateOnlineFix(IReadOnlyList<(uint Id, string Name)> dlcs, IReadOnlyList<AchievementModel> achs)
  {
    var outputPath = Path.Combine(baseFolder, "steam_misc", "extra_crk", "OnlineFix", "OnlineFix.ini");
    Log.Instance.Write(Log.Kind.Info, "Generating OnlineFix config");

    List<string> lines =
    [
      "[Main]",
      $"RealAppId={appInfoModel.AppId}",
      "FakeAppId=480",
      $"Language={(CleanLine(language).Length > 0 ? CleanLine(language) : "english")}",
      "BuildId=0",
      "InstallDir=",
      "UnlockAllDLC=false",
      "",
      "[Misc]",
      "ExtraProtection=false",
      "PhotonIntegration=false",
      "EmulateTicket=false",
      "SteamRemotePlay=false",
      "",
      "[Interfaces]",
      "Apps=true",
      "User=true",
      "Utils=true",
      "Storage=true",
      "UserStats=true",
      "Friends=true",
      "UGC=true",
      "Inventory=true",
      "AppTicket=true",
    ];

    var achievementLines = achs
      .Where(a => !string.IsNullOrWhiteSpace(a.InternalName))
      .Select(a =>
      {
        var displayName = LocalizedValue(a.FriendlyNameTranslations);
        if (string.IsNullOrEmpty(displayName))
        {
          displayName = a.InternalName;
        }
        return $"{CleanLine(a.InternalName)}={displayName}";
      })
      .ToList();
    if (achievementLines.Count > 0)
    {
      lines.Add("");
      lines.Add("[Achievements]");
      lines.AddRange(achievementLines);
    }

    if (dlcs.Count > 0)
    {
      lines.Add("");
      lines.Add("[DLC]");
      foreach (var dlc in dlcs)
      {
        lines.Add($"{dlc.Id}={CleanLine(dlc.Name)}");
      }
    }

    WriteText(outputPath, string.Join("\n", lines).TrimEnd() + "\n");
  }

  void GenerateAli213(IReadOnlyList<(uint Id, string Name)> dlcs)
  {
    var outputPath = Path.Combine(baseFolder, "steam_misc", "extra_crk", "ALI213", "SteamConfig.ini");
    Log.Instance.Write(Log.Kind.Info, "Generating ALI213 config");

    List<string> lines =
    [
      "[Settings]",
      $"; The Game AppID (https://store.steampowered.com/app/{appInfoModel.AppId}/)",
      $"AppID = {appInfoModel.AppId}",
      "",
      "; Source steam_api(64).dll version (optional)",
      "API =",
      "",
      "; Player name you'll have in-game",
      $"PlayerName = {(CleanLine(accountName).Length > 0 ? CleanLine(accountName) : "VALVE")}",
      "",
      "; Game Language",
      $"Language = {(CleanLine(language).Length > 0 ? CleanLine(language) : "english")}",
      "",
      "; Save types: 0=VALVE(game dir), 1=VALVE(my documents), 4=RELOADED,",
      "; 5=SKIDROW, 6=FLT, 7=CODEX(3.0.4+), 8=CODEX(1.0.0.0+)",
      "SaveType = 0",
      "",
      "UnLockListedDLCOnly=1",
      "",
      "[DLC]",
      "; To unlock a DLC, use this format: AppID = DLC Name",
    ];
    foreach (var dlc in dlcs)
    {
      lines.Add($"{dlc.Id} = {CleanLine(dlc.Name)}");
    }
    lines.AddRange((string[])
    [
      "",
      "[Option]",
      "; Block network connections made by the game",
      "FullBlockNetwork=1",
      "",
      "; Redirect file handles to .valve",
      "FileRedirectCheck=1",
      "",
      "; DECRYPT_STEAM_STUB: 1=steam_api, 2=SteamClient, 0=disabled",
      "DECRYPT_STEAM_STUB=0",
    ]);

    WriteText(outputPath, string.Join("\n", lines).TrimEnd() + "\n");
  }

  void GenerateCreamApi(IReadOnlyList<(uint Id, string Name)> dlcs)
  {
    var outputPath = Path.Combine(baseFolder, "steam_misc", "extra_crk", "CreamAPI", "cream_api.ini");
    Log.Instance.Write(Log.Kind.Info, "Generating CreamAPI config");

    var unlockAll = dlcs.Count == 0;
    List<string> lines =
    [
      "[steam]",
      $"appid = {appInfoModel.AppId}",
      $"language = {(CleanLine(language).Length > 0 ? CleanLine(language) : "english")}",
      $"unlockall = {(unlockAll ? "true" : "false")}",
      "orgapi = steam_api_o.dll",
      "orgapi64 = steam_api64_o.dll",
      "extraprotection = false",
      "forceoffline = false",
      ";lowviolence = true",
      ";purchasetimestamp = 0",
      "",
      "[steam_misc]",
      "disableuserinterface = false",
      "",
      "[dlc]",
      "; Format: <dlc_id> = <dlc_description>",
    ];
    foreach (var dlc in dlcs)
    {
      lines.Add($"{dlc.Id} = {CleanLine(dlc.Name)}");
    }

    WriteText(outputPath, string.Join("\n", lines).TrimEnd() + "\n");
  }

  void GenerateSmokeApi(IReadOnlyList<(uint Id, string Name)> dlcs)
  {
    var outputPath = Path.Combine(baseFolder, "steam_misc", "extra_crk", "SmokeAPI", "SmokeAPI.config.json");
    Log.Instance.Write(Log.Kind.Info, "Generating SmokeAPI v4 config");

    var extraDlcs = new JsonObject();
    if (dlcs.Count > 0)
    {
      var dlcMap = new JsonObject();
      foreach (var dlc in dlcs)
      {
        dlcMap[dlc.Id.ToString(CultureInfo.InvariantCulture)] = CleanLine(dlc.Name);
      }
      extraDlcs[appInfoModel.AppId.ToString(CultureInfo.InvariantCulture)] = new JsonObject
      {
        ["dlcs"] = dlcMap,
      };
    }

    var config = new JsonObject
    {
      ["$schema"] = "https://raw.githubusercontent.com/acidicoala/SmokeAPI/refs/tags/v4.0.0/res/SmokeAPI.schema.json",
      ["$version"] = 4,
      ["logging"] = false,
      ["log_steam_http"] = false,
      ["default_app_status"] = "unlocked",
      ["override_app_status"] = new JsonObject(),
      ["override_dlc_status"] = new JsonObject(),
      ["auto_inject_inventory"] = true,
      ["extra_inventory_items"] = new JsonArray(),
      ["extra_dlcs"] = extraDlcs,
    };

    Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
    Utils.WriteJson(config, outputPath);
    File.AppendAllText(outputPath, "\n", Utils.Utf8EncodingNoBom);
  }

  void GenerateSmoke(IReadOnlyList<(uint Id, string Name)> dlcs)
  {
    var outputPath = Path.Combine(baseFolder, "steam_misc", "extra_crk", "Smoke", "smoke.config.zon");
    Log.Instance.Write(Log.Kind.Info, "Generating Smoke v5 config");

    List<string> lines =
    [
      ".{",
      "    .version = 4,",
      "    .logging = false,",
      "    .default_app_status = .unlocked,",
      "    .auto_inject_inventory = true,",
      "    .override_app_status = .{},",
      "    .override_dlc_status = .{},",
    ];

    if (dlcs.Count > 0)
    {
      lines.Add("    .extra_dlcs = .{");
      lines.Add("        .{");
      lines.Add($"            .app_id = {appInfoModel.AppId},");
      lines.Add("            .dlcs = .{");
      foreach (var dlc in dlcs)
      {
        lines.Add($"                .{{ .id = {dlc.Id}, .name = {ZonQuote(dlc.Name)} }},");
      }
      lines.Add("            },");
      lines.Add("        },");
      lines.Add("    },");
    }
    else
    {
      lines.Add("    .extra_dlcs = .{},");
    }

    lines.Add("    .extra_inventory_items = .{},");
    lines.Add("}");

    WriteText(outputPath, string.Join("\n", lines) + "\n");
  }
}
