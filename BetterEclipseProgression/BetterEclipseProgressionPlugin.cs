using BepInEx;
using BepInEx.Configuration;
using RoR2;
using System.Linq;

namespace BetterEclipseProgression;

[BepInPlugin(PluginGUID, PluginName, PluginVersion)]
public class BetterEclipseProgressionPlugin : BaseUnityPlugin
{
    private const string PluginGUID = PluginAuthor + "." + PluginName;
    private const string PluginAuthor = "InkyaRev";
    private const string PluginName = "BetterEclipseProgression";
    private const string PluginVersion = "1.0.1";

    private ConfigEntry<bool> AllowFinalEclipseUnlock;

    public void Awake()
    {
        Log.Init(Logger);

        AllowFinalEclipseUnlock = Config.Bind(
            "General",
            "AllowFinalEclipseUnlock",
            false,
            "Allow finishing the final Eclipse level for other survivors."
        );

        On.RoR2.EclipseRun.OnClientGameOver += (orig, self, report) =>
        {
            if (!report.gameEnding.isWin)
            {
                orig(self, report);
                return;
            }

            var playerInstances = PlayerCharacterMasterController.instances;
            foreach (var playerInstance in playerInstances)
            {
                var networkUser = playerInstance.networkUser;
                var localUser = networkUser?.localUser;
                if (localUser is null) continue;

                var lastEclipseUnlock = EclipseRun.GetEclipseLevelUnlockablesForSurvivor(networkUser.GetSurvivorPreference())
                    .LastOrDefault();

                var hadLastEclipseUnlock = lastEclipseUnlock is not null && localUser.userProfile.HasUnlockable(lastEclipseUnlock);

                Logger.LogDebug("lastEclipseUnlock: " + lastEclipseUnlock + " hadLastEclipseUnlock: " + hadLastEclipseUnlock);

                orig(self, report);

                if ( hadLastEclipseUnlock || (lastEclipseUnlock is null) || (!localUser.userProfile.HasUnlockable(lastEclipseUnlock)) ) return;

                foreach (var survivor in SurvivorCatalog.survivorDefs)
                {
                    if ( survivor == networkUser.GetSurvivorPreference() ) continue; // since orig(self, report) already gives +1 eclipse level

                    var completedEclipseLevel = EclipseRun.GetNetworkUserSurvivorCompletedEclipseLevel(networkUser, survivor);
                    var nextEclipseLevelUnlock = EclipseRun.GetEclipseLevelUnlockablesForSurvivor(survivor)
                        .ElementAtOrDefault(completedEclipseLevel);
                    var lastEclipseLevelUnlock = EclipseRun.GetEclipseLevelUnlockablesForSurvivor(survivor)
                        .LastOrDefault();
                    Logger.LogDebug("completedEclipseLevel: " + completedEclipseLevel + " nextEclipseLevelUnlock: " + nextEclipseLevelUnlock);
                    if ( (nextEclipseLevelUnlock is not null) && (AllowFinalEclipseUnlock.Value || !nextEclipseLevelUnlock.Equals(lastEclipseLevelUnlock)) )
                    {
                        localUser.userProfile.GrantUnlockable(nextEclipseLevelUnlock);
                        Logger.LogInfo("Granted " + nextEclipseLevelUnlock);
                    }
                }

                return;
            }
        };
    }
}