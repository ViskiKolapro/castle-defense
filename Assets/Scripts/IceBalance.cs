using UnityEngine;

// 1/2 on the right are spells, 3/4 on the left are basic attack upgrades.
// Both cards and combat use the same values. Percent bonuses are fractions.
public readonly struct IceBalance
{
    public const float Slow=.5f, ChillSeconds=3f, SplashFraction=.5f;
    public const float FlatGrowth=5f, ExtraRadius=.5f;
    public const float BaseRadius=1.4f, BaseDepth=.85f;
    public static readonly Vector2 SplashRadius=new Vector2(.32f,.20f);
    public readonly int Stage, Cost, Mana, Shots;
    public readonly string Name;
    public readonly float Cooldown, Freeze, PostChill, AttackBonus, SpeedBonus, ColdBonus, CritBonus;
    public readonly int SpellBase, SpellFactor;
    public bool Strip => Stage==1 || Stage==2;
    public bool Barrage => Stage>=3;
    public bool Second => Stage==2 || Stage==4;
    // One ground projection for targeting, hit tests and the painted rim.
    public const float GroundAspect=.46f;
    public Vector2 Radius
    {
        get
        {
            if(Strip)return new Vector2(BaseRadius,BaseDepth);
            float extra=Barrage?ExtraRadius:0f;
            // Preserve the old area for both ranks.
            float x=Mathf.Sqrt((BaseRadius+extra)*(BaseDepth+extra)/GroundAspect);
            return new Vector2(x,x*GroundAspect);
        }
    }
    public float WhiteDamage(int level) => (SpellBase + FlatGrowth * Mathf.Max(0,level-1)) * SpellFactor;
    public float SpellDamage(int level,float externalFlat=0f,float externalBonus=0f)
        => (WhiteDamage(level)+externalFlat)*Mathf.Max(0,1f+externalBonus);

    IceBalance(int stage,string name,int mana,float cd,float freeze,float slow,int damage,int factor,int shots,float cold,float crit)
    {
        Stage=stage; Name=name; Mana=mana; Cooldown=cd; Freeze=freeze; PostChill=slow;
        Cost=stage==0?0:stage==2||stage==4?20:10;
        SpellBase=damage; SpellFactor=factor; Shots=shots;
        AttackBonus=stage>=3?3f:0; SpeedBonus=stage>=3?3f:0; ColdBonus=cold; CritBonus=crit;
    }
    static readonly IceBalance[] Forms={
        new IceBalance(0,"Ледяной маг",200,10,1,0,300,1,1,0,0),
        new IceBalance(1,"Криомант",400,8,1.5f,1,1000,1,1,3,.20f),
        new IceBalance(2,"Повелитель зимы",600,7,2,2,1000,2,1,6,.25f),
        new IceBalance(3,"Ледяной охотник",200,10,1,0,300,3,2,3,0),
        new IceBalance(4,"Владыка мерзлоты",300,8,2,0,300,3,3,6,0)
    };
    public static IceBalance For(int n)=>Forms[n>=0&&n<Forms.Length?n:0];
    public static int ValidMask(int mask)
    {
        mask &= 15;
        if((mask&2)!=0)mask|=1;
        if((mask&8)!=0)mask|=4;
        return mask;
    }
    public static bool Owns(int mask,int stage)=>stage==0||(stage>=1&&stage<=4&&(mask&(1<<(stage-1)))!=0);
    public static bool CanBuy(int mask,int stage)=>stage>0&&stage<=4&&!Owns(mask,stage)&&(!For(stage).Second||Owns(mask,stage-1));
}
