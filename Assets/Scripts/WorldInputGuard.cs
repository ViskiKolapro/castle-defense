using System.Collections.Generic;
using UnityEngine;

public static class WorldInputGuard
{
    static readonly HashSet<string> names = new HashSet<string> {
        "KeepSoundSettings","HeroPanel",
        "HeroListPanel",
        "CityArcherPanel",
        "CastleUpgradePanel",
        "EvolutionPanel",
        "EvolutionInfoPanel",
        "EvolutionInfoPanel2",
        "VictoriaEvolutionPanel",
        "VictoriaRedElfEvolution1InfoPanel",
        "VictoriaRedElfEvolution2InfoPanel",
        "VictoriaBlueElfEvolution1InfoPanel",
        "VictoriaBlueElfEvolution2InfoPanel",
        "CrossbowEvolutionModal",
        "SupportEvolutionModal", "FireMageEvolutionModal", "PausePanel",
        "UpgradePacks","StormEvolution","UpdatePanel"
    };
    public static bool IsBlocked()
    {
        if(SpellAim.Busy||BattleResultsUI.IsStatsOpen) return true;
        foreach(Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            if(t!=null && names.Contains(t.name) && t.gameObject.scene.IsValid()) return true;
        return false;
    }
}
