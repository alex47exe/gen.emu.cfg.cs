using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace gen.emu.types.Models.StatsAndAchievements;

public class AchievementGroupModel
{
  public string GroupId { get; set; } = string.Empty;

  public JsonNode Name { get; set; } = string.Empty;

  public int Order { get; set; }

  public uint? DlcAppId { get; set; }

  public IReadOnlyList<string> AchievementApiNames { get; set; } = new List<string>();
}
