using UnityEngine;

// The original Hero sprites remain the sources for cards/portraits, colliders and firing logic.
// These assets are imported in advance. No blits, readbacks or transient render targets.
public static class TowerMiniature
{
    const string Path="ForestKeep/Watch/";
    static readonly string[] prefix={"Bow","Vic","Cross","Fire","Ice","Gold","Lore"};
    static readonly Sprite[] sprites=new Sprite[35];
    static readonly bool[] failed=new bool[35];
    public static bool Enabled {get;private set;}=true;
    public static int Revision {get;private set;}
    public static int Count {get;private set;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear()
    {
        System.Array.Clear(sprites,0,sprites.Length);
        System.Array.Clear(failed,0,failed.Length);
        Count=0;Enabled=true;Refresh();
    }
    public static void Toggle(){Enabled=!Enabled;Refresh();}
    public static void Refresh(){unchecked{Revision++;}}
    public static float Scale(Sprite art,float edge)
    {
        Vector3 size=art.bounds.size;
        return Mathf.Min(edge*.87f/size.y,edge*.915f/size.x);
    }
    public static Sprite Get(Hero hero)
    {
        if(!hero||!Enabled)return null;
        if(hero.IsBeast||hero.IsShadeCaster||hero.IsNecro||hero.IsVoid||hero.IsStorm)return hero.readySprite;
        int role,form;
        switch(hero.heroName)
        {
            case "Bow Master":role=0;form=hero.activeEvolution;break;
            case "Victoria":role=1;form=hero.victoriaActiveEvolution;break;
            case "Crossbowman":role=2;form=hero.crossbowActiveEvolution;break;
            case "Fire Mage":role=3;form=hero.fireActiveEvolution;break;
            case IceMageSetup.Name:
                role=4;form=hero.TryGetComponent<IceMageCombat>(out var ice)?ice.Stage:0;break;
            case "Treasurer":case "Lorekeeper":
                role=hero.heroName=="Treasurer"?5:6;
                form=hero.TryGetComponent<SupportHero>(out var support)?support.stage:0;break;
            default:return null;
        }
        form=Mathf.Clamp(form,0,role==0||role>=5?2:4);
        int key=5*role+form;
        if(!sprites[key]&&!failed[key])
        {
            string id=Path+prefix[role]+form;
            sprites[key]=Resources.Load<Sprite>(id);
            if(!sprites[key]){failed[key]=true;Debug.LogWarning("Test08 · Нет "+id+". Использую исходную позу.");}
            else Count++;
        }
        return sprites[key];
    }
}
