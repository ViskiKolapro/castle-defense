using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class WaveBattleStats
{
    [Serializable] public sealed class DamageRow
    {
        public string Name;
        public double Amount;
    }
    [Serializable] public sealed class HeroForm
    {
        public string Name;
        public int Evolution;
    }
    [Serializable] public sealed class Report
    {
        public int Wave, Kills, ChestGold, ChestEmeralds, ChestBoosts;
        public int BossesFromWave, BossesFromGold, BossesFromXp;
        public bool Victory;
        public float StartTime, Duration;
        public double CastleDamage;
        public bool HasDefense, HasAvoidance;
        public double MissSaved, DodgeSaved, BlockSaved;
        public bool HasVampirismData;
        public double HealthDrained, ManaDrained;
        public double ArmorSaved, MagicSaved;
        public int ProtectedOrcs, ProtectedBosses;
        public long Gold, Experience, Emeralds;
        public long TreasurerActiveGold, LorekeeperActiveExperience;
        public bool HasActiveSupportRewards;
        public List<DamageRow> Units = new List<DamageRow>();
        public List<DamageRow> Summons = new List<DamageRow>();
        public List<DamageRow> Effects = new List<DamageRow>();
        public List<DamageRow> Totals = new List<DamageRow>();
        public List<HeroForm> Forms = new List<HeroForm>();
    }
    [Serializable] sealed class HistoryData
    {
        public List<Report> Reports = new List<Report>();
    }
    const int Limit=300;
    static Report active;
    static HistoryData history=new HistoryData();
    static bool loaded, playerHistory;
    static string PathFor(bool player)=>Path.Combine(Application.persistentDataPath,player?"wave_history.json":"wave_history_dev.json");
    public static IReadOnlyList<Report> History => history.Reports;
    public static Report Last => history.Reports.Count>0?history.Reports[0]:null;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){active=null;history=new HistoryData();loaded=false;}
    public static void LoadHistory()
    {
        if(loaded)return;
        loaded=true;playerHistory=PlayerProgress.Instance!=null && PlayerProgress.Instance.enablePersistentSave;
        try
        {
            string p=PathFor(playerHistory);
            if(!File.Exists(p))return;
            var data=JsonUtility.FromJson<HistoryData>(File.ReadAllText(p));
            if(data==null||data.Reports==null)return;
            var seen=new HashSet<int>();
            foreach(var r in data.Reports)
            {
                if(r==null||r.Wave<1||!seen.Add(r.Wave))continue;
                r.Units=r.Units??new List<DamageRow>();r.Summons=r.Summons??new List<DamageRow>();
                r.Effects=r.Effects??new List<DamageRow>();r.Totals=r.Totals??new List<DamageRow>();
                r.Forms=r.Forms??new List<HeroForm>();
                r.Units=MergeSquads(r.Units);r.Totals=MergeSquads(r.Totals);
                history.Reports.Add(r);
                if(history.Reports.Count>=Limit)break;
            }
        }
        catch(Exception e){Debug.LogWarning("Wave history could not be loaded: "+e.Message);}
    }
    static void SaveHistory()
    {
        string p=PathFor(playerHistory), temp=p+".tmp";
        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(temp,JsonUtility.ToJson(history));
            if(!File.Exists(p))File.Move(temp,p);
            else
            {
                try{File.Replace(temp,p,null);}
                catch(PlatformNotSupportedException){File.Copy(temp,p,true);File.Delete(temp);}
            }
        }
        catch(Exception e){Debug.LogWarning("Wave history could not be saved: "+e.Message);}
    }
    public static void ClearSavedPlayerHistory()
    {
        try
        {
            string p=PathFor(true);if(File.Exists(p))File.Delete(p);
            if(File.Exists(p+".tmp"))File.Delete(p+".tmp");
            if(loaded&&playerHistory)history=new HistoryData();
        }
        catch(Exception e){Debug.LogWarning("Wave history could not be cleared: "+e.Message);}
    }
    public static void Begin(int wave)
    {
        endedAt=-1;LoadHistory();active=new Report{Wave=wave,StartTime=Time.time,HasActiveSupportRewards=true,HasDefense=true,HasAvoidance=true,HasVampirismData=true};
        foreach(var h in UnityEngine.Object.FindObjectsByType<Hero>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(h==null||!h.isInstalled||!h.isPurchased)continue;
            int evolution=h.IsBeast?h.Pack.Stage:h.IsShadeCaster&&h.ShadeCaster?h.ShadeCaster.Stage:h.IsNecro&&h.Necro?h.Necro.Stage:h.IsVoid&&h.VoidUnit?h.VoidUnit.Stage:h.IsStorm&&h.Storm?h.Storm.Stage:h.IsIceMage&&h.Ice!=null?h.Ice.Stage:h.IsSupport&&h.Support!=null?h.Support.stage:h.IsFireMage?h.fireActiveEvolution:h.IsCrossbowman?h.crossbowActiveEvolution:h.heroName=="Victoria"?h.victoriaActiveEvolution:h.activeEvolution;
            active.Forms.Add(new HeroForm{Name=h.heroName,Evolution=evolution});
        }
    }
    public enum BossSource { Wave, Treasurer, Lorekeeper }
    public static void BossSpawned(BossSource source)
    {
        if(active==null)return;
        if(source==BossSource.Treasurer)active.BossesFromGold++;
        else if(source==BossSource.Lorekeeper)active.BossesFromXp++;
        else active.BossesFromWave++;
    }
    public static string Source(Component c,bool summoned)
    {
        if(c==null)return summoned?"Дух грозы":"Другой источник";
        if(summoned)return "Дух грозы "+c.gameObject.name.Replace("ThunderClone_","");
        var h=c.GetComponentInParent<Hero>();if(h!=null)return h.heroName;
        var archer=c.GetComponentInParent<CityArcherUnit>();
        if(archer!=null)
        {
            var parts=archer.name.Split('_');
            if(parts.Length==3)return "Городские лучники — отряд "+parts[1].TrimStart('S');
            return archer.name;
        }
        return c.gameObject.name;
    }
    static string SquadName(string key)
    {
        if(string.IsNullOrEmpty(key))return "Другой источник";
        if(key.StartsWith("Лучник ",StringComparison.Ordinal))
        {
            var parts=key.Substring("Лучник ".Length).Split('/');
            if(parts.Length==2&&int.TryParse(parts[0].Trim(),out int squad))return "Городские лучники — отряд "+squad;
        }
        return key;
    }
    static List<DamageRow> MergeSquads(List<DamageRow> from)
    {
        var merged=new List<DamageRow>();
        foreach(var r in from)if(r!=null)Add(merged,SquadName(r.Name),r.Amount);
        return merged;
    }
    static void Add(List<DamageRow> rows,string key,double amount)
    {
        DamageRow row=null;
        for(int i=0;i<rows.Count;i++)
            if(rows[i].Name==key){row=rows[i];break;}
        if(row==null){row=new DamageRow{Name=key};rows.Add(row);}
        row.Amount+=amount;
    }
    public static void Damage(string key,bool summoned,float amount,string effect=null,string owner=null)
    {
        if(active==null||amount<=0||float.IsNaN(amount)||float.IsInfinity(amount))return;
        if(string.IsNullOrEmpty(key))key="Другой источник";
        if(string.IsNullOrEmpty(owner))owner=summoned?"Crossbowman":key;
        if(!string.IsNullOrEmpty(effect))Add(active.Effects,effect,amount);
        else Add(summoned?active.Summons:active.Units,key,amount);
        Add(active.Totals,owner,amount);
    }
    public static void Vampirism(float health,float mana)
    {
        if(active==null)return;
        if(health>0 && !float.IsInfinity(health))active.HealthDrained+=health;
        if(mana>0 && !float.IsInfinity(mana))active.ManaDrained+=mana;
    }
    public static bool Defense(float saved,bool magic,bool boss,bool firstHit,CombatHitFlags cause=CombatHitFlags.None)
    {
        if(active==null || saved<=0f || float.IsNaN(saved) || float.IsInfinity(saved))return false;
        if(cause==CombatHitFlags.Miss) active.MissSaved+=saved;
        else if(cause==CombatHitFlags.Dodge) active.DodgeSaved+=saved;
        else if(cause==CombatHitFlags.Block) active.BlockSaved+=saved;
        else if(magic)active.MagicSaved+=saved;
        else active.ArmorSaved+=saved;
        if(firstHit){
            if(boss)active.ProtectedBosses++;
            else active.ProtectedOrcs++;
        }
        return true;
    }
    public static void Reward(long gold,long xp,long emeralds)
    {
        if(active==null)return;active.Gold+=gold;active.Experience+=xp;active.Emeralds+=emeralds;
    }
    public static void SupportActiveReward(long gold,long xp)
    {
        if(active==null)return;
        active.TreasurerActiveGold+=Math.Max(0L,gold);
        active.LorekeeperActiveExperience+=Math.Max(0L,xp);
    }
    public static void Chest(int coins,int gems,int boost)
    {
        if(active==null)return;
        active.ChestGold+=coins;
        active.ChestEmeralds+=gems;
        if(boost>0)active.ChestBoosts++;
    }
    static float endedAt=-1;
    public static void EndClock(){endedAt=Time.time;}
    public static void Kill(){if(active!=null)active.Kills++;}
    public static void CastleDamage(float amount){if(active!=null)active.CastleDamage+=Math.Max(0,amount);}
    public static void Cancel(){active=null;}
    public static void Finish(bool victory,int wave)
    {
        LoadHistory();
        if(active==null)active=new Report{Wave=wave,StartTime=Time.time};
        active.Victory=victory;active.Wave=wave;active.Duration=Mathf.Max(0,(victory&&endedAt>=0?endedAt:Time.time)-active.StartTime);
        history.Reports.RemoveAll(r=>r.Wave==wave);
        history.Reports.Insert(0,active);active=null;
        if(history.Reports.Count>Limit)history.Reports.RemoveRange(Limit,history.Reports.Count-Limit);
        SaveHistory();
    }
}
