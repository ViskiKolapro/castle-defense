using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class SaveSystem : MonoBehaviour
{
    [Serializable] public class HeroSave
    {
        public string heroName;
        public int heroLevel;
        public bool isPurchased;
        public bool isInstalled;
        public int installedSlot;
        public bool evolution1Purchased;
        public bool evolution2Purchased;
        public int activeEvolution;
        public bool victoriaRedEvolution1Purchased;
        public bool victoriaRedEvolution2Purchased;
        public bool victoriaBlueEvolution1Purchased;
        public bool victoriaBlueEvolution2Purchased;
        public int victoriaActiveEvolution;
        public bool crossbowEvolution1Purchased, crossbowEvolution2Purchased;
        public bool crossbowThunder1Purchased, crossbowThunder2Purchased;
        public int crossbowActiveEvolution;
        public bool fireMagic1Purchased, fireMagic2Purchased, firePhysical1Purchased, firePhysical2Purchased;
        public int fireActiveEvolution;
        public bool support1, support2;
        public int packMask,packStage;
        public int shadeCasterMask,shadeCasterStage;
        public int necroMask,necroStage;
        public int voidMask,voidStage;
        public int stormMask,stormStage;
        public int iceOwnedMask, iceStage;
        public int supportStage, supportCasts, supportPendingBoss;

        static void Preserve(ref int mask, ref int stage, int previous, int equipped, int allowed)
        {
            if(stage>0 && stage<=3 && (allowed & (1<<stage))!=0) mask |= 1<<stage;
            if(equipped>0 && equipped<=3 && (allowed & (1<<equipped))!=0) previous |= 1<<equipped;
            previous &= allowed;
            if(stage==0 && equipped>0 && equipped<=3 && (previous & ~mask & (1<<equipped))!=0)
                stage=equipped;
            mask |= previous;
        }
        public void PreservePurchases(HeroSave old)
        {
            if(old==null || old.heroName!=heroName)return;
            if(heroName=="Treasurer"||heroName=="Lorekeeper"){
                support2 |= old.support2;
                support1 |= old.support1 || support2;
                isPurchased |= old.isPurchased || support1;
                if(old.isPurchased)heroLevel=Math.Max(old.heroLevel,heroLevel);
            }
            if(!isPurchased)return;
            Preserve(ref stormMask,ref stormStage,old.stormMask,old.stormStage,14);
            Preserve(ref voidMask,ref voidStage,old.voidMask,old.voidStage,6);
            Preserve(ref necroMask,ref necroStage,old.necroMask,old.necroStage,2);
            Preserve(ref shadeCasterMask,ref shadeCasterStage,old.shadeCasterMask,old.shadeCasterStage,6);
            Preserve(ref packMask,ref packStage,old.packMask,old.packStage,6);
        }

    }

    [Serializable] public class SquadSave
    {
        public bool purchased;
        public int level;
        public int archerCount;
        public bool removed;
    }

    [Serializable] public class SaveData
    {
        public int saveVersion = 13;
        public bool cityRecruitment25, thunderPrice36;
        public long goldCarry,xpCarry,markedGoldCarry,markedXpCarry;
        public long gold;
        public int emeralds;
        public int playerLevel;
        public int currentExperience;
        public int currentWave;
        public int lastCompletedWave;
        public int castleLevel;
        public List<HeroSave> heroes = new List<HeroSave>();
        public SquadSave squad1 = new SquadSave();
        public SquadSave squad2 = new SquadSave();
    }

    PlayerProgress progress;
    string SavePath => Path.Combine(Application.persistentDataPath, "save.json");
    Coroutine autosaveRoutine;
    bool saveReady, backupMade;
    readonly Dictionary<string, HeroSave> loadedHeroes = new Dictionary<string, HeroSave>(StringComparer.Ordinal);

    void Awake()
    {
        progress = GetComponent<PlayerProgress>();
    }

    IEnumerator Start()
    {
        yield return null;

        if (progress == null) progress = PlayerProgress.Instance;
        if (progress == null || !progress.enablePersistentSave) yield break;

        if (progress.resetSaveOnPlay)
        {
            DeleteSave();
            progress.resetSaveOnPlay = false;
        }

        Load();
        autosaveRoutine = StartCoroutine(AutosaveLoop());
    }

    IEnumerator AutosaveLoop()
    {
        var wait = new WaitForSecondsRealtime(1f);
        while (true)
        {
            yield return wait;
            Save();
        }
    }

    public void Save()
    {
        if (progress == null || !progress.enablePersistentSave || !saveReady) return;

        SaveData d = new SaveData
        {
            cityRecruitment25 = true,
            thunderPrice36 = true,
            goldCarry = progress.goldCarry,
            xpCarry = progress.xpCarry,
            markedGoldCarry = progress.markedGoldCarry,
            markedXpCarry = progress.markedXpCarry,
            gold = progress.gold,
            emeralds = progress.emeralds,
            playerLevel = progress.level,
            currentExperience = progress.currentExperience
        };

        WaveSpawner waves = FindAnyObjectByType<WaveSpawner>();
        if (waves != null)
        {
            d.currentWave = Mathf.Max(1, waves.currentWave);
            d.lastCompletedWave = Mathf.Max(0, waves.lastCompletedWave);
        }

        Castle castle = FindAnyObjectByType<Castle>();
        if (castle != null) d.castleLevel = Mathf.Max(1, castle.castleLevel);

        Hero[] heroes = FindObjectsByType<Hero>(FindObjectsInactive.Include);
        foreach (Hero h in heroes)
        {
            if (h == null || string.IsNullOrWhiteSpace(h.heroName)) continue;
            var record=new HeroSave
            {
                heroName = h.heroName,
                heroLevel = h.heroLevel,
                isPurchased = h.isPurchased,
                isInstalled = h.isInstalled,
                installedSlot = h.installedSlot,
                evolution1Purchased = h.evolution1Purchased,
                evolution2Purchased = h.evolution2Purchased,
                activeEvolution = h.activeEvolution,
                victoriaRedEvolution1Purchased = h.victoriaRedEvolution1Purchased,
                victoriaRedEvolution2Purchased = h.victoriaRedEvolution2Purchased,
                victoriaBlueEvolution1Purchased = h.victoriaBlueEvolution1Purchased,
                victoriaBlueEvolution2Purchased = h.victoriaBlueEvolution2Purchased,
                victoriaActiveEvolution = h.victoriaActiveEvolution,
                crossbowEvolution1Purchased = h.crossbowEvolution1Purchased,
                crossbowEvolution2Purchased = h.crossbowEvolution2Purchased,
                crossbowThunder1Purchased = h.crossbowThunder1Purchased,
                crossbowThunder2Purchased = h.crossbowThunder2Purchased,
                crossbowActiveEvolution = h.crossbowActiveEvolution,
                fireMagic1Purchased=h.fireMagic1Purchased, fireMagic2Purchased=h.fireMagic2Purchased, firePhysical1Purchased=h.firePhysical1Purchased, firePhysical2Purchased=h.firePhysical2Purchased, fireActiveEvolution=h.fireActiveEvolution,
                packMask=h.IsBeast&&h.Pack?h.Pack.Mask:0,packStage=h.IsBeast&&h.Pack?h.Pack.Stage:0,
                shadeCasterMask=h.IsShadeCaster&&h.ShadeCaster?h.ShadeCaster.Mask:0,shadeCasterStage=h.IsShadeCaster&&h.ShadeCaster?h.ShadeCaster.Stage:0,
                necroMask=h.IsNecro&&h.Necro?h.Necro.Mask:0,necroStage=h.IsNecro&&h.Necro?h.Necro.Stage:0,
                voidMask=h.IsVoid&&h.VoidUnit?h.VoidUnit.Mask:0,voidStage=h.IsVoid&&h.VoidUnit?h.VoidUnit.Stage:0,
                stormMask=h.IsStorm&&h.Storm?h.Storm.Mask:0,stormStage=h.IsStorm&&h.Storm?h.Storm.Stage:0,
                iceOwnedMask=h.IsIceMage&&h.Ice!=null?h.Ice.OwnedMask:0,iceStage=h.IsIceMage&&h.Ice!=null?h.Ice.Stage:0,
                support1=h.Support!=null&&h.Support.owned1,support2=h.Support!=null&&h.Support.owned2,supportStage=h.Support!=null?h.Support.stage:0,supportCasts=h.Support!=null?h.Support.casts:0,supportPendingBoss=h.Support!=null?h.Support.pendingBoss:0
            };
            if(loadedHeroes.TryGetValue(h.heroName,out var old)){
                if(h.IsSupport && old.isPurchased && (!h.Support || !h.isPurchased))record=old;
                else record.PreservePurchases(old);
            }
            if(h.IsSupport){
                int index=d.heroes.FindIndex(x=>x.heroName==h.heroName);
                if(index>=0){
                    var duplicate=d.heroes[index];
                    if(duplicate.isPurchased&&(!record.isPurchased||duplicate.isInstalled&&!record.isInstalled)){
                        duplicate.PreservePurchases(record);continue;
                    }
                    record.PreservePurchases(duplicate);d.heroes.RemoveAt(index);
                }
            }
            d.heroes.Add(record);
        }

        foreach (var entry in loadedHeroes)
        {
            if (!d.heroes.Exists(h => h.heroName == entry.Key))
                d.heroes.Add(entry.Value);
        }

        CityArcherManager archers = FindAnyObjectByType<CityArcherManager>();
        if (archers != null)
        {
            CopySquadToSave(archers.squad1, d.squad1);
            CopySquadToSave(archers.squad2, d.squad2);
        }

        try
        {
            string tempPath = SavePath + ".tmp";
            File.WriteAllText(tempPath, JsonUtility.ToJson(d, true));
            if (File.Exists(SavePath))
            {
                if (!backupMade)
                {
                    string backupPath = SavePath + "." + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".bak";
                    File.Copy(SavePath, backupPath, false);
                    backupMade = true;
                }
                File.Replace(tempPath, SavePath, null);
            }
            else
            {
                File.Move(tempPath, SavePath);
                backupMade = true;
            }
            loadedHeroes.Clear();
            foreach (var h in d.heroes)
                if (h != null && !string.IsNullOrWhiteSpace(h.heroName))
                {
                    h.PreservePurchases(h);
                    loadedHeroes[h.heroName] = h;
                }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Save failed: " + e.Message);
        }
    }

    static int RecruitCredit(SquadSave squad)
    {
        if (squad == null || !squad.purchased || squad.level != 3 || squad.archerCount != 3)
            return 0;
        return 10;
    }

    public void Load()
    {
        if (progress == null || !progress.enablePersistentSave) return;
        saveReady = false;
        backupMade = false;
        loadedHeroes.Clear();
        if (!File.Exists(SavePath)) { saveReady = true; return; }

        try
        {
            SaveData d = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            if (d == null || d.heroes == null || d.saveVersion>new SaveData().saveVersion)
                throw new InvalidDataException("Unsupported save data");
            foreach (var h in d.heroes)
                if (h != null && !string.IsNullOrWhiteSpace(h.heroName))
                {
                    h.PreservePurchases(h);
                    loadedHeroes[h.heroName] = h;
                }

            progress.goldCarry = d.goldCarry;
            progress.xpCarry = d.xpCarry;
            progress.markedGoldCarry = d.markedGoldCarry;
            progress.markedXpCarry = d.markedXpCarry;
            progress.gold = Math.Max(0L, d.gold);
            progress.emeralds = d.thunderPrice36 ? d.emeralds : Mathf.Max(0,d.emeralds);
            progress.level = Mathf.Max(1, d.playerLevel);
            progress.currentExperience = Mathf.Max(0, d.currentExperience);

            WaveSpawner waves = FindAnyObjectByType<WaveSpawner>();
            if (waves != null)
            {
                waves.currentWave = Mathf.Max(1, d.currentWave);
                waves.lastCompletedWave = Mathf.Max(0, d.lastCompletedWave);
                waves.UpdateWaveText();
            }

            Castle castle = FindAnyObjectByType<Castle>();
            if (castle != null)
            {
                castle.castleLevel = Mathf.Clamp(d.castleLevel,1,Castle.LevelCap);
                castle.ApplyLevelStats(true);
            }

            Hero[] heroes = FindObjectsByType<Hero>(FindObjectsInactive.Include);
            foreach (Hero h in heroes)
            {
                HeroSave hs = d.heroes.Find(x => x != null && x.heroName == h.heroName);
                if(h.IsSupport&&hs!=null){
                    foreach(var other in d.heroes){
                        if(other==null||other==hs||other.heroName!=h.heroName)continue;
                        if(other.isPurchased&&(!hs.isPurchased||other.isInstalled&&!hs.isInstalled)){
                            other.PreservePurchases(hs);hs=other;
                        }else hs.PreservePurchases(other);
                    }
                    hs.PreservePurchases(hs);
                }
                if (hs == null) continue;
                float baseDamage = h.damage - (h.levelLoaded37 ? h.heroLevel*h.damagePerLevel : 0f);
                h.levelLoaded37=true;
                h.heroLevel = hs.isPurchased ? Mathf.Clamp(hs.heroLevel,0,h.maxHeroLevel) : 0;
                h.damage = baseDamage+h.heroLevel*h.damagePerLevel;
                h.ApplyArcherBalance();
                h.isPurchased = hs.isPurchased;
                h.installedSlot = hs.isInstalled ? Mathf.Clamp(hs.installedSlot, 1, HeroSlotManager.TotalSlots) : 0;
                h.SetInstalled(hs.isInstalled);
                h.evolution1Purchased = hs.evolution1Purchased || hs.evolution2Purchased;
                h.evolution2Purchased = hs.evolution2Purchased;
                int loadedEvolution = hs.activeEvolution;
                if (d.saveVersion < 5 && loadedEvolution == 0 && h.heroName == "Bow Master")
                {
                    if (hs.evolution2Purchased) loadedEvolution = 2;
                    else if (hs.evolution1Purchased) loadedEvolution = 1;
                }
                h.SetActiveEvolution(loadedEvolution);
                h.victoriaRedEvolution1Purchased = hs.victoriaRedEvolution1Purchased || hs.victoriaRedEvolution2Purchased;
                h.victoriaRedEvolution2Purchased = hs.victoriaRedEvolution2Purchased;
                h.victoriaBlueEvolution1Purchased = hs.victoriaBlueEvolution1Purchased || hs.victoriaBlueEvolution2Purchased;
                h.victoriaBlueEvolution2Purchased = hs.victoriaBlueEvolution2Purchased;
                int loadedVictoriaEvolution = hs.victoriaActiveEvolution;
                if (d.saveVersion < 6 && loadedVictoriaEvolution == 0 && h.heroName == "Victoria")
                {
                    if (hs.victoriaBlueEvolution2Purchased) loadedVictoriaEvolution = 4;
                    else if (hs.victoriaRedEvolution2Purchased) loadedVictoriaEvolution = 2;
                    else if (hs.victoriaRedEvolution1Purchased) loadedVictoriaEvolution = 1;
                    else if (hs.victoriaBlueEvolution1Purchased) loadedVictoriaEvolution = 3;
                }
                h.SetVictoriaActiveEvolution(loadedVictoriaEvolution);
                h.crossbowEvolution1Purchased = hs.crossbowEvolution1Purchased || hs.crossbowEvolution2Purchased;
                h.crossbowEvolution2Purchased = hs.crossbowEvolution2Purchased;
                h.crossbowThunder1Purchased = hs.crossbowThunder1Purchased || hs.crossbowThunder2Purchased;
                h.crossbowThunder2Purchased = hs.crossbowThunder2Purchased;
                h.SetCrossbowActiveEvolution(hs.crossbowActiveEvolution);
                h.fireMagic1Purchased=hs.fireMagic1Purchased||hs.fireMagic2Purchased;
                h.fireMagic2Purchased=hs.fireMagic2Purchased;
                h.firePhysical1Purchased=hs.firePhysical1Purchased||hs.firePhysical2Purchased;
                h.firePhysical2Purchased=hs.firePhysical2Purchased;
                h.SetFireActiveEvolution(hs.fireActiveEvolution);
                if(h.IsBeast&&h.Pack)h.Pack.Restore(hs.packMask,hs.packStage);
                if(h.IsShadeCaster&&h.ShadeCaster)h.ShadeCaster.Restore(hs.shadeCasterMask,hs.shadeCasterStage);
                if(h.IsNecro&&h.Necro)h.Necro.Restore(hs.necroMask,hs.necroStage);
                if(h.IsVoid&&h.VoidUnit)h.VoidUnit.Restore(hs.voidMask,hs.voidStage);
                if(h.IsStorm&&h.Storm)h.Storm.Restore(hs.stormMask,hs.stormStage);
                if(h.IsIceMage && h.Ice!=null)h.Ice.Restore(hs.iceOwnedMask,hs.iceStage);
                if(h.IsSupport&&h.Support!=null){var sup=h.Support;sup.owned1=hs.support1||hs.support2;sup.owned2=hs.support2;sup.casts=Mathf.Clamp(hs.supportCasts,0,SupportHero.CastsPerBoss-1);sup.pendingBoss=Mathf.Max(hs.supportPendingBoss,0);sup.SetStage(hs.supportStage);}
            }

            CityArcherManager archers = FindAnyObjectByType<CityArcherManager>();
            if (archers != null)
            {
                CopySaveToSquad(d.squad1, archers.squad1);
                CopySaveToSquad(d.squad2, archers.squad2);
                archers.ApplyLoadedProgress();
            }

            HeroSlotManager slots = FindAnyObjectByType<HeroSlotManager>();
            if (slots != null) slots.ApplyLoadedProgress();
            if (castle != null) castle.ApplyHeroSlotUnlocks();

            int credit = d.cityRecruitment25 ? 0 : RecruitCredit(d.squad1) + RecruitCredit(d.squad2);
            if (credit > 0)
                progress.gold += Math.Min((long)credit, long.MaxValue - progress.gold);
            progress.RefreshUI();
            saveReady = true;
            if (credit > 0)
                Debug.Log("Test25 • Возврат за найм городских лучников: +" + credit + " золота");
            if (credit > 0 || !d.thunderPrice36)
            {
                Save();
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Load failed; original save is protected from overwriting. " + e.Message);
        }
    }

    static void CopySquadToSave(CityArcherSquad src, SquadSave dst)
    {
        if (src == null || dst == null) return;
        dst.purchased = src.purchased;
        dst.level = src.level;
        dst.archerCount = src.archerCount;
        dst.removed = src.removed;
    }

    static void CopySaveToSquad(SquadSave src, CityArcherSquad dst)
    {
        if (src == null || dst == null) return;
        dst.purchased = src.purchased;
        dst.level = Mathf.Clamp(src.level,0,CityArcherSquad.LevelCap);
        dst.archerCount = Mathf.Clamp(src.archerCount, 0, 10);
        dst.removed = src.removed;
    }

    public void DeleteSave()
    {
        try
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            loadedHeroes.Clear();
            backupMade = false;
            WaveBattleStats.ClearSavedPlayerHistory();
        }
        catch (Exception e) { Debug.LogWarning("Could not delete save: " + e.Message); }
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) Save();
    }

    void OnApplicationFocus(bool focused){
        if(!focused && saveReady && Application.isPlaying)Save();
    }
    void OnApplicationQuit()
    {
        Save();
    }
}
