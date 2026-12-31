using Roxyz0501.Dalamud.CommonUi;

namespace BaitBeacon;

internal static class CommandReference
{
    public const string Command = "/baitbeacon";

    public static PluginCommand CreateRow() => new(Command, new InfoText(
        Loc.Get("en", "CommandHelp"), Loc.Get("ja", "CommandHelp"),
        Loc.Get("de", "CommandHelp"), Loc.Get("fr", "CommandHelp"),
        Loc.Get("ko", "CommandHelp"), Loc.Get("zh-Hans", "CommandHelp"),
        Loc.Get("zh-Hant", "CommandHelp")));
}
