using System;

using BepInEx;

using HalfRoof.Core;
using HalfRoof.Pieces;

using Jotunn.Managers;
using Jotunn.Utils;

namespace HalfRoof;

[BepInPlugin(PluginGUID, PluginName, PluginVersion)]
[BepInDependency(Jotunn.Main.ModGuid)]
[NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
public class HalfRoofPlugin : BaseUnityPlugin
{
    public const string PluginGUID = "javidahmed64592.halfroof";
    public const string PluginName = "Half Roof";
    public const string PluginVersion = "0.1.0";

    private bool _knownRecipesUpdated;

    private void Awake()
    {
        Translations.Load();
        PrefabManager.OnVanillaPrefabsAvailable += AddRoofs;
    }

    private void Update()
    {
        if (Player.m_localPlayer == null || ObjectDB.instance == null)
        {
            _knownRecipesUpdated = false;
            return;
        }

        // The hammer only shows pieces the character knows, and it doesn't look for new ones by itself.
        if (!_knownRecipesUpdated)
        {
            _knownRecipesUpdated = true;
            Player.m_localPlayer.UpdateKnownRecipesList();
        }
    }

    private void AddRoofs()
    {
        // This happens each time the main menu opens, but the pieces stay.
        PrefabManager.OnVanillaPrefabsAvailable -= AddRoofs;

        RoofFactory factory = new(Logger);
        foreach (RoofDefinition definition in RoofRegistry.All)
        {
            try
            {
                factory.Build(definition);
            }
            catch (Exception e)
            {
                Logger.LogError("Couldn't make " + definition.Name + ": " + e);
            }
        }

        factory.Finish();
        Logger.LogInfo("Added " + RoofRegistry.All.Count + " roofs.");
    }
}
