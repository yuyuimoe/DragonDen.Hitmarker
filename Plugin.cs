using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using DragonDen.Hitmarker.Patches;
using DragonDen.Hitmarker.Utilities;
using UnityEngine;

namespace DragonDen.Hitmarker;

[BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
[BepInDependency("com.SPT.custom", "4.0")]
public class Plugin : BaseUnityPlugin
{
    public new static ManualLogSource Logger { get; set; }
    public static string ModPath { get; private set; }
    public static string SoundsPath { get; private set; }

    public void Awake()
    {
        Logger ??= BepInEx.Logging.Logger.CreateLogSource("DragonDen.Hitmarker");
        ModPath = Assembly.GetExecutingAssembly().Location;
        SoundsPath = Path.Combine(Path.GetDirectoryName(ModPath), "Sounds");
        Settings.Init(Config);
        PatchManager.EnablePatches();
    }
}