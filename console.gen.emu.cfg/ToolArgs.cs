using CommandLine;
using CommandLine.Text;
using System.Globalization;
using System.Text;

namespace console.gen.emu.cfg;

public class ToolArgs
{
  private static ToolArgs? _instance;
  public static ToolArgs Instance => _instance ??= new ToolArgs();


  // https://github.com/commandlineparser/commandline
  public class Options
  {
    [Option('u', "uname", Default = null, Required = false,
      HelpText = "login unsername")]
    public string? Username { get; private set; } = null;

    [Option('p', "upass", Default = null, Required = false,
      HelpText = "login password")]
    public string? Password { get; private set; } = null;

    [Option("anon", Default = false, Required = false,
      HelpText = "login as an anonymous account, these have very limited access and cannot get all app details")]
    public bool AnonLogin { get; private set; }

    [Option("offline", Default = false, Required = false,
      HelpText = "don't make any online connections and restore app details from backup")]
    public bool IsOfflineMode { get; private set; }



    [Option("frombackup", Default = false, Required = false,
      HelpText = "restore each app information from previous backup")]
    public bool RestoreFromBackup { get; private set; }

    [Option("reldir", Default = false, Required = false,
      HelpText = "use current working directory for the output")]
    public bool UseRelativeOutputDir { get; private set; }

    [Option("relout", Default = false, Required = false,
      HelpText = "write _OUTPUT relative to the current working directory")]
    public bool RelativeOutputDir { get; private set; }

    [Option("relraw", Default = false, Required = false,
      HelpText = "write generated files directly to the current working directory")]
    public bool RelativeRawOutputDir { get; private set; }

    [Option("preset", Default = 1, Required = false,
      HelpText = "preset folder number under _DEFAULT to copy (default 1)")]
    public int PresetNumber { get; private set; } = 1;

    [Option("name", Default = false, Required = false,
      HelpText = "use '<safe app name> _ <appid>' as the output folder name")]
    public bool UseAppNameInOutputDir { get; private set; }

    [Option("clr", Default = false, Required = false,
      HelpText = "delete the output folder before generating")]
    public bool CleanOutput { get; private set; }

    [Option("skipclouddirs", Default = false, Required = false,
      HelpText = "skip generating cloud-save directories")]
    public bool SkipCloudDirs { get; private set; }

    [Option("tok", Default = false, Required = false,
      HelpText = "save the Steam refresh token for later logins")]
    public bool SaveRefreshToken { get; private set; }

    [Option("find", Default = false, Required = false,
      HelpText = "search for an appid using store search results")]
    public bool FindAppId { get; private set; }
    


    [Option("noextrainfo", Default = false, Required = false,
      HelpText = "don't query the Steam API (appdetails) for extra app info")]
    public bool SkipAdditionalInfo { get; private set; }

    [Option("noinv", Default = false, Required = false,
      HelpText = "skip downloading inventory items definitions")]
    public bool SkipInventoryItems { get; private set; }

    [Option("nodemos", Default = false, Required = false,
      HelpText = "skip downloading info about any demos available for the app")]
    public bool SkipDemos { get; private set; }

    [Option("nodlcs", Default = false, Required = false,
      HelpText = "skip downloading info about any DLCs available for the app")]
    public bool SkipDlcs { get; private set; }

    [Option("nocontroller", Default = false, Required = false,
      HelpText = "skip downloading controller info & configuration files")]
    public bool SkipController { get; private set; }

    [Option("noreview", Default = false, Required = false,
      HelpText = "don't query Steam API for the IDs of the app reviewers")]
    public bool SkipReviewers { get; private set; }

    [Option("nostatsach", Default = false, Required = false,
      HelpText = "skip downloading stats & achievements schema")]
    public bool SkipStatsAndAchievements { get; private set; }

    [Option("noachicon", Default = false, Required = false,
      HelpText = "skip downloading achievements icons")]
    public bool SkipAchievementsIcons { get; private set; }



    [Option("icons", Default = false, Required = false,
      HelpText = "download some icons for each app")]
    public bool DownloadIcons { get; private set; }

    [Option("imgs", Default = false, Required = false,
      HelpText = "download common images for each app: steam generated background, icon, logo, etc...")]
    public bool DownloadCommonImages { get; private set; }

    [Option("scrn", Default = false, Required = false,
      HelpText = "download screenshots for each app if they're available")]
    public bool DownloadScreenshots { get; private set; }

    [Option("thumbs", Default = false, Required = false,
      HelpText = "download screenshots thumbnails for each app if they're available")]
    public bool DownloadScreenshotsThumbnails { get; private set; }

    [Option("vid", Default = false, Required = false,
      HelpText = "download the first video available for each app: trailer, gameplay, announcement, etc...")]
    public bool DownloadVideo { get; private set; }

    [Option("vidlow", Default = false, Required = false,
      HelpText = "download low-resolution app videos")]
    public bool DownloadVideoLow { get; private set; }

    [Option("vidmax", Default = false, Required = false,
      HelpText = "download maximum-resolution app videos")]
    public bool DownloadVideoMax { get; private set; }

    [Option("scx", Default = false, Required = false,
      HelpText = "download Steam Card Exchange market images")]
    public bool DownloadScx { get; private set; }

    [Option("acw", Default = false, Required = false,
      HelpText = "generate and package Achievement Watcher schemas")]
    public bool GenerateAchievementWatcher { get; private set; }

    [Option("cdx", Default = false, Required = false,
      HelpText = "generate CODEX API-only steam_emu.ini")]
    public bool GenerateCodex { get; private set; }

    [Option("cdx_sc", Default = false, Required = false,
      HelpText = "generate CODEX SteamClient steam_emu.ini")]
    public bool GenerateCodexSteamClient { get; private set; }

    [Option("cdx_all", Default = false, Required = false,
      HelpText = "generate all CODEX profiles")]
    public bool GenerateCodexAll { get; private set; }

    [Option("rne", Default = false, Required = false,
      HelpText = "generate RUNE regular steam_emu.ini")]
    public bool GenerateRune { get; private set; }

    [Option("rne_steak", Default = false, Required = false,
      HelpText = "generate RUNE Steakclient config")]
    public bool GenerateRuneSteakClient { get; private set; }

    [Option("rne_sc", Default = false, Required = false,
      HelpText = "generate RUNE SteamClient config")]
    public bool GenerateRuneSteamClient { get; private set; }

    [Option("rne_all", Default = false, Required = false,
      HelpText = "generate all RUNE profiles")]
    public bool GenerateRuneAll { get; private set; }

    [Option("tenoke", Default = false, Required = false,
      HelpText = "generate TENOKE tenoke.ini")]
    public bool GenerateTenoke { get; private set; }

    [Option("onlinefix", Default = false, Required = false,
      HelpText = "generate OnlineFix.ini")]
    public bool GenerateOnlineFix { get; private set; }

    [Option("ali213", Default = false, Required = false,
      HelpText = "generate ALI213 SteamConfig.ini")]
    public bool GenerateAli213 { get; private set; }

    [Option("creamapi", Default = false, Required = false,
      HelpText = "generate CreamAPI cream_api.ini")]
    public bool GenerateCreamApi { get; private set; }

    [Option("smokeapi", Default = false, Required = false,
      HelpText = "generate legacy SmokeAPI v4 config")]
    public bool GenerateSmokeApi { get; private set; }

    [Option("smoke", Default = false, Required = false,
      HelpText = "generate Smoke v5 config")]
    public bool GenerateSmoke { get; private set; }

    [Option("smoke_all", Default = false, Required = false,
      HelpText = "generate both SmokeAPI v4 and Smoke v5 configs")]
    public bool GenerateSmokeAll { get; private set; }

    [Option("emu_all", Default = false, Required = false,
      HelpText = "generate configs for all supported extra emulators")]
    public bool GenerateAllEmulators { get; private set; }
    
    [Option("invicons", Default = false, Required = false,
      HelpText = "download small inventory icons (WARNING takes long time)")]
    public bool DownloadInventoryIcons { get; private set; }
    
    [Option("inviconslarge", Default = false, Required = false,
      HelpText = "download large inventory icons (WARNING takes long time)")]
    public bool DownloadInventoryLargeIcons { get; private set; }



    //[Option("template", Default = "", Required = false,
    //  HelpText = "path to a file to use as a template, its content will be substituted with the actual app details")]
    //public string TemplateFilepath { get; private set; } = string.Empty;



    [Option("nolog", Default = false, Required = false,
      HelpText = "disable logging")]
    public bool DisableLogging { get; private set; }

    [Option('v', "verbose", Default = false, Required = false,
      HelpText = "make logging verbose")]
    public bool VerboseLogging { get; private set; } = false;

    [Option("nologcolor", Default = false, Required = false,
      HelpText = "don't output colored logs in the console")]
    public bool NoColoredConsoleLog { get; private set; }



    [Usage]
    public static IEnumerable<Example> Examples
    {
      get
      {
        yield return new Example("Example: grab everything", new Options
        {
          VerboseLogging = true,
          DownloadIcons = true,
          DownloadCommonImages = true,
          DownloadScreenshots = true,
          DownloadScreenshotsThumbnails = true,
          DownloadVideo = true,
          DownloadInventoryIcons = true,
          DownloadInventoryLargeIcons = true,
        });
      }
    }
  }


  Options? options;
  public Options GetOptions => options is not null ? options : throw new InvalidOperationException("Not parsed yet");

  readonly HashSet<uint> appids = [];
  public IReadOnlyList<uint> GetAppIds => appids.ToList();

  public string HelpText { get; private set; } = string.Empty;

  public string VersionText { get; private set; } = string.Empty;

  public void ParseCmdline(IEnumerable<string> args)
  {
    options = null;
    appids.Clear();
    List<string> strings = [];
    foreach (string arg in args)
    {
      if (uint.TryParse(arg, CultureInfo.InvariantCulture, out var appid))
      {
        appids.Add(appid);
      }
      else
      {
        strings.AddRange(NormalizeArg(arg));
      }
    }

    using var helpOrVerWriter = new StringWriter();

    void OnError(IEnumerable<Error> errors)
    {
      foreach (var error in errors)
      {
        switch (error.Tag)
        {
          case ErrorType.UnknownOptionError:
            {
              var err = (UnknownOptionError)error;
              if (err.Token.Equals("help", StringComparison.OrdinalIgnoreCase))
              {
                HelpText = helpOrVerWriter.ToString();
              }
              else if (err.Token.Equals("version", StringComparison.OrdinalIgnoreCase))
              {
                VersionText = helpOrVerWriter.ToString();
              }
              else
              {
                throw new ArgumentException($"Invalid argument <Type: {error.Tag} - {error.GetType()}>: '{error}'");
              }
            }
            break;
          case ErrorType.HelpRequestedError:
          case ErrorType.HelpVerbRequestedError:
            HelpText = helpOrVerWriter.ToString();
            break;
          case ErrorType.VersionRequestedError:
            VersionText = helpOrVerWriter.ToString();
            break;
          default:
            throw new ArgumentException($"Invalid argument <Type: {error.Tag} - {error.GetType()}>: '{error}'");
        }
      }
    }

    var parser = new Parser(settings =>
    {
      settings.IgnoreUnknownArguments = true;
      settings.ParsingCulture = CultureInfo.InvariantCulture;
      settings.AutoHelp = true;
      settings.HelpWriter = helpOrVerWriter;
      settings.AutoVersion = true;
    });
    parser
      .ParseArguments<Options>(strings)
      .WithParsed(opt => options = opt)
      .WithNotParsed(OnError)
      ;
  }

  static IEnumerable<string> NormalizeArg(string arg)
  {
    if (string.IsNullOrEmpty(arg))
    {
      yield break;
    }

    var lower = arg.ToLowerInvariant();
    if (lower is "-def1" or "-def2" or "-def3" or "-def4" or "-def5")
    {
      yield return "--preset";
      yield return lower[^1..];
      yield break;
    }

    var aliases = new Dictionary<string, string[]>
    {
      ["-anon"] = ["--anon"],
      ["-tok"] = ["--tok"],
      ["-find"] = ["--find"],
      ["-scr"] = ["--scrn", "--thumbs"],
      ["-vids_low"] = ["--vidlow", "--vid"],
      ["-vids_max"] = ["--vidmax", "--vid"],
      ["-img"] = ["--imgs"],
      ["-name"] = ["--name"],
      ["-scx"] = ["--scx"],
      ["-acw"] = ["--acw"],
      ["-clr"] = ["--clr"],
      ["-rel_out"] = ["--relout"],
      ["-rel_raw"] = ["--relraw"],
      ["-skip_ach"] = ["--nostatsach", "--noachicon"],
      ["-skip_con"] = ["--nocontroller"],
      ["-skip_inv"] = ["--noinv"],
      ["-skip_cld"] = ["--skipclouddirs"],
      ["-cdx"] = ["--cdx"],
      ["-cdx_sc"] = ["--cdx_sc"],
      ["-cdx_steamclient"] = ["--cdx_sc"],
      ["-cdx_all"] = ["--cdx_all"],
      ["-rne"] = ["--rne"],
      ["-rne_steak"] = ["--rne_steak"],
      ["-rne_steakclient"] = ["--rne_steak"],
      ["-rne_sc"] = ["--rne_sc"],
      ["-rne_steamclient"] = ["--rne_sc"],
      ["-rne_all"] = ["--rne_all"],
      ["-tenoke"] = ["--tenoke"],
      ["-tnk"] = ["--tenoke"],
      ["-onlinefix"] = ["--onlinefix"],
      ["-onfix"] = ["--onlinefix"],
      ["-ali213"] = ["--ali213"],
      ["-creamapi"] = ["--creamapi"],
      ["-cream"] = ["--creamapi"],
      ["-smokeapi"] = ["--smokeapi"],
      ["-smoke"] = ["--smoke"],
      ["-smoke_v5"] = ["--smoke"],
      ["-smoke_all"] = ["--smoke_all"],
      ["-emu_all"] = ["--emu_all"],
    };

    if (aliases.TryGetValue(lower, out var replacement))
    {
      foreach (var item in replacement)
      {
        yield return item;
      }
      yield break;
    }

    yield return arg;
  }

}
