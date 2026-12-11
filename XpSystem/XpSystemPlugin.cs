using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using LabApi.Events.CustomHandlers;
using LabApi.Features;
using LabApi.Features.Wrappers;
using LabApi.Loader.Features.Paths;
using LabApi.Loader.Features.Plugins;
using MEC;
using XpSystem.ApiManager;
using XpSystem.Storage;
using Version = System.Version;

namespace XpSystem;

internal class XpSystemPlugin : Plugin<Config>
{
    internal static XpSystemPlugin Singleton;
    private CoroutineHandle _autoSaveHandle;
    private EventHandlers _eventHandlers;
    private Harmony _harmony;

    public override string Name => "XpSystem";

    public override string Description => "XP system with ranks and badge display.";

    public override string Author => "MedveMarci";

    public override Version Version { get; } = new(2, 0, 0, 1);

    public override Version RequiredApiVersion => new(LabApiProperties.CompiledVersion);

    public override void Enable()
    {
        try
        {
            Singleton = this;

            string rootDirectory = Path.Combine(PathManager.Configs.FullName, Config.DataFolder);
            string dataDirectory = Config.SeparateByPort ? Path.Combine(rootDirectory, Server.Port.ToString()) : rootDirectory;
            if (Config.SeparateByPort)
                CopyLegacyDataFile(rootDirectory, dataDirectory, Config.DataFileName);
            XpStorage.Initialize(dataDirectory, Config.DataFileName);

            _eventHandlers = new EventHandlers();
            CustomHandlersManager.RegisterEventsHandler(_eventHandlers);

            XpInfoMenu.Register();

            _harmony = new Harmony($"{Author}.{Name}");
            _harmony.PatchAll(typeof(XpSystemPlugin).Assembly);

            int interval = Math.Max(10, Config.AutoSaveIntervalSeconds);
            _autoSaveHandle = Timing.RunCoroutine(AutoSaveCoroutine(interval));
        }
        catch (Exception ex)
        {
            LogManager.Error($"Failed to enable: {ex}");
        }
    }

    public override void Disable()
    {
        try
        {
            Timing.KillCoroutines(_autoSaveHandle);

            if (_eventHandlers != null)
                CustomHandlersManager.UnregisterEventsHandler(_eventHandlers);

            XpInfoMenu.Unregister();

            _harmony?.UnpatchAll(_harmony.Id);
            _harmony = null;

            BadgeManager.Restore();

            XpStorage.Save();
            XpStorage.Unload();

            _eventHandlers = null;

            Singleton = null;
        }
        catch (Exception ex)
        {
            LogManager.Error($"Failed to disable: {ex}");
        }
    }

    private static void CopyLegacyDataFile(string rootDirectory, string dataDirectory, string fileName)
    {
        string legacyPath = Path.Combine(rootDirectory, fileName);
        string targetPath = Path.Combine(dataDirectory, fileName);
        if (!File.Exists(legacyPath) || File.Exists(targetPath))
            return;

        Directory.CreateDirectory(dataDirectory);
        File.Copy(legacyPath, targetPath);
        LogManager.Info($"Copied legacy XP data file '{legacyPath}' to '{targetPath}'.");
    }

    private static IEnumerator<float> AutoSaveCoroutine(int intervalSeconds)
    {
        while (true)
        {
            yield return Timing.WaitForSeconds(intervalSeconds);
            XpStorage.SaveInBackground();
        }
    }
}