// ExtendedRaidTime - a client mod for SPT 5.0.
// It adds extra real-life hours to the raid timer, in solo raids and in Fika co-op raids.
// The amount is set in the F12 menu.
//
// If you know Python: "using" is like "import", // is like #,
// and curly braces { } do the job that indentation does in Python.

using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using EFT;
using EFT.UI.BattleTimer;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace ExtendedRaidTime;

// This line tells BepInEx the mod's unique ID, its display name and its version.
[BepInPlugin("com.extendedraidtime.client", "Extended Raid Time", "1.2.0")]
// Load after SPT's own core plugin.
[BepInDependency("com.sptushonka.core")]
// If Fika is installed, load after it too. "Soft" means the mod also works without Fika.
[BepInDependency(FikaId, BepInDependency.DependencyFlags.SoftDependency)]
public class Plugin : BasePlugin
{
    // Fika's unique mod ID.
    private const string FikaId = "com.fika.core";

    // The setting shown in the F12 menu. "float" means a decimal number.
    internal static ConfigEntry<float> ExtraHours;

    // Used to write messages to BepInEx/LogOutput.log.
    internal static ManualLogSource LogSource;

    // BepInEx runs Load() once, when the game starts.
    public override void Load()
    {
        LogSource = Log;

        ExtraHours = Config.Bind(
            "General",              // section heading in the menu
            "Extra raid time (hours)", // name of the setting
            12f,                    // default value (the f means "float")
            new ConfigDescription(
                "Real-life hours added on top of each map's normal raid time. "
                + "0 = normal raid time, 0.5 = 30 extra minutes. "
                + "Changes apply to the next raid you start. In Fika raids, the host's setting is used.",
                new AcceptableValueRange<float>(0f, 72f))); // lowest and highest allowed

        // Switch on the patches defined below.
        new RaidTimePatch().Enable();

        TryEnable(new RaidClockPatch(), "Clock fix not applied, so the clock may hide full days");

        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(FikaId))
        {
            TryEnable(new FikaRaidTimePatch(), "Fika support not applied, so Fika raids won't be extended");
        }

        LogSource.LogInfo($"Loaded. Raids will be extended by {ExtraHours.Value} hour(s).");
    }

    // Switches on an optional patch. If a game or Fika update breaks it, this writes a warning
    // to the log and carries on, so the rest of the mod still works.
    // (try/catch is C#'s version of Python's try/except.)
    private static void TryEnable(ModulePatch patch, string warning)
    {
        try
        {
            patch.Enable();
        }
        catch (Exception error)
        {
            LogSource.LogWarning($"{warning}: {error.Message}");
        }
    }

    // Takes the normal raid length and returns the extended one.
    internal static TimeSpan AddExtraTime(TimeSpan normal)
    {
        TimeSpan extended = normal + TimeSpan.FromHours(ExtraHours.Value);
        LogSource.LogInfo(
            $"Raid time changed from {normal.TotalMinutes:0} to {extended.TotalMinutes:0} minutes.");
        return extended;
    }
}

// A "patch" makes our code run when one of the game's own methods runs.
public class RaidTimePatch : ModulePatch
{
    // Which game method to hook: LocalGame.Create, which sets up solo raids.
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(LocalGame), nameof(LocalGame.Create));
    }

    // A "prefix" runs just BEFORE the game's method.
    // "sessionTime" is the raid length the game is about to use. The name has to match the
    // game's own parameter name. "ref" means that our change is passed on to the game.
    [PatchPrefix]
    public static void Prefix(ref Il2CppSystem.TimeSpan sessionTime)
    {
        // The game has its own TimeSpan type, so convert to C#'s and back.
        TimeSpan extended = Plugin.AddExtraTime(new TimeSpan(sessionTime.Ticks));
        sessionTime = new Il2CppSystem.TimeSpan(extended.Ticks);
    }
}

// Fika sets up its raids with its own class, CoopGame, so it needs its own patch.
// The host's raid length is what counts: Fika sends it to everyone who joins.
public class FikaRaidTimePatch : ModulePatch
{
    // Fika's class is looked up by name, so the mod can be built and run without Fika.
    protected override MethodBase GetTargetMethod()
    {
        Type coopGame = AccessTools.TypeByName("Fika.Core.Main.GameMode.CoopGame");
        return AccessTools.DeclaredMethod(coopGame, "Create");
    }

    // Fika uses C#'s own TimeSpan, so there's nothing to convert here.
    [PatchPrefix]
    public static void Prefix(ref TimeSpan sessionTime)
    {
        sessionTime = Plugin.AddExtraTime(sessionTime);
    }
}

// The game's clock leaves out full days, so 72 h 40 min would show as 00:40:00.
// This patch shows the total hours instead: 72:40:00.
public class RaidClockPatch : ModulePatch
{
    // The game method that writes the remaining time on the clock.
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(TimerPanel), nameof(TimerPanel.SetTimerText));
    }

    // A "postfix" runs just AFTER the game's method, so our text replaces the game's.
    // "__instance" is the clock itself (like "self"). "__0" is the method's first argument:
    // the time left.
    [PatchPostfix]
    public static void Postfix(TimerPanel __instance, Il2CppSystem.TimeSpan __0)
    {
        TimeSpan left = new TimeSpan(__0.Ticks);

        // Under 24 hours the game's own text is already right.
        if (left.TotalHours < 24)
        {
            return;
        }

        __instance.TimerText.text = FormatTime(left);
    }

    // Turns a time into text such as 72:40:00. ":00" means "always show at least two digits".
    public static string FormatTime(TimeSpan time)
    {
        int totalHours = (int)time.TotalHours; // whole hours, including those from full days
        return $"{totalHours:00}:{time.Minutes:00}:{time.Seconds:00}";
    }
}
