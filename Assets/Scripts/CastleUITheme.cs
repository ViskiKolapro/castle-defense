using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class CastleUITheme
{
    public static readonly Color Gold=new Color(0.92f,0.74f,0.40f);
    public static readonly Color Ivory=new Color(0.96f,0.91f,0.80f);
    public static readonly Color Green=new Color(0.39f,0.85f,0.61f);
    public static readonly Color Red=new Color(0.98f,0.40f,0.38f);
    static Sprite panel, button, coin, gem;
    static TMP_FontAsset font;
    public static TMP_FontAsset Font
    {
        get
        {
            if(font==null)
            {
                var prog=PlayerProgress.Instance;
                if(prog!=null && prog.levelText!=null)font=prog.levelText.font;
                if(font==null)font=TMP_Settings.defaultFontAsset;
            }
            return font;
        }
    }
    // Numbers up to six digits are displayed verbatim. Only display changes.
    public static string Compact(long v)
    {
        if(v<1000000L)return v.ToString(CultureInfo.InvariantCulture);
        decimal n=v;string[] suffix={"","K","M","B","T","Qa","Qi"};
        int i=0;while(n>=1000m && i<suffix.Length-1){n/=1000m;i++;}
        n=Math.Floor(n*100m)/100m;
        return n.ToString("0.##",CultureInfo.InvariantCulture)+suffix[i];
    }
    public static Sprite Frame(bool isButton=false)
    {
        if(isButton && button!=null)return button;
        if(!isButton && panel!=null)return panel;
        const int size=64;
        var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);
        tex.name=isButton?"BrassButton":"BrassPanel";tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;
        Color dark=isButton?new Color(.19f,.15f,.105f):new Color(.054f,.075f,.095f);
        Color light=isButton?new Color(.38f,.27f,.15f):new Color(.12f,.16f,.20f);
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
        {
            int edge=Mathf.Min(Mathf.Min(x,size-1-x),Mathf.Min(y,size-1-y));
            int corner=Mathf.Min(x,size-1-x)+Mathf.Min(y,size-1-y);
            Color c=Color.Lerp(dark,light,y/(size-1f));
            if(corner<4)c=Color.clear;
            else if(edge==0)c=new Color(.11f,.065f,.03f);
            else if(edge==1)c=new Color(.63f,.42f,.19f);
            else if(edge==2)c=Gold;
            else if(edge==3)c=new Color(.32f,.21f,.10f);
            else if(edge==5)c=new Color(.35f,.28f,.18f);
            if(corner>=5 && corner<=8 && edge>0 && edge<5)c=Gold;
            tex.SetPixel(x,y,c);
        }
        tex.Apply();
        var sp=Sprite.Create(tex,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(9,9,9,9));
        if(isButton)button=sp;else panel=sp;
        return sp;
    }
    public static RectTransform Rect(Transform parent,string name,Vector2 min,Vector2 max,Vector2 offsetMin,Vector2 offsetMax)
    {
        var child=parent.Find(name);
        RectTransform r=child as RectTransform;
        if(r==null){var g=new GameObject(name,typeof(RectTransform));r=(RectTransform)g.transform;r.SetParent(parent,false);}
        Place(r,min,max,offsetMin,offsetMax);return r;
    }
    public static void Place(RectTransform r,Vector2 min,Vector2 max,Vector2 offsetMin,Vector2 offsetMax)
    {
        if(r==null)return;
        r.anchorMin=min;r.anchorMax=max;r.pivot=new Vector2(.5f,.5f);
        r.offsetMin=offsetMin;r.offsetMax=offsetMax;r.localScale=Vector3.one;r.localRotation=Quaternion.identity;
    }
    public static void Zone(RectTransform r,float x,float y,float w,float h)
        => Place(r,new Vector2(x,y),new Vector2(x+w,y+h),Vector2.zero,Vector2.zero);
    public static Image ImageAt(RectTransform r,Color color,Sprite sprite=null,bool raycast=false)
    {
        var img=r.GetComponent<Image>();if(img==null)img=r.gameObject.AddComponent<Image>();
        img.sprite=sprite;img.color=color;img.raycastTarget=raycast;
        img.type=sprite!=null && sprite.border.sqrMagnitude>0?Image.Type.Sliced:Image.Type.Simple;return img;
    }
    // The original action button and listeners stay in place. Only its label
    // and non-interactive price graphics are arranged inside the button.
    public static void PriceButton(Button button,TMP_Text caption,string action,long? price,bool emerald=false,bool inline=false)
    {
        if(button==null||caption==null)return;
        var icon=button.transform.Find("ActionCurrencyIcon") as RectTransform;
        var value=button.transform.Find("ActionPriceValue") as RectTransform;
        caption.text=action;
        if(!price.HasValue)
        {
            if(icon!=null)icon.gameObject.SetActive(false);
            if(value!=null)value.gameObject.SetActive(false);
            Place(caption.rectTransform,Vector2.zero,Vector2.one,new Vector2(4,3),new Vector2(-4,-3));
            StyleText(caption,23,Ivory,TextAlignmentOptions.Center);
            return;
        }
        string digits=price.Value.ToString("N0",CultureInfo.CurrentCulture);
        if(inline)
        {
            // E.g. "Купить: 20 [gem]" in one line.
            if(value!=null)value.gameObject.SetActive(false);
            caption.text=action+": "+digits;
            Zone(caption.rectTransform,.025f,.05f,.78f,.90f);
            StyleText(caption,20,Ivory,TextAlignmentOptions.Center);
            icon=Rect(button.transform,"ActionCurrencyIcon",new Vector2(.80f,.20f),new Vector2(.96f,.80f),Vector2.zero,Vector2.zero);
        }
        else
        {
            Zone(caption.rectTransform,.04f,.47f,.92f,.48f);
            StyleText(caption,19,Ivory,TextAlignmentOptions.Center);
            float numberWidth=Mathf.Clamp(.074f*digits.Length,.16f,.64f);
            float start=(1f-numberWidth-.15f-.025f)*.5f;
            icon=Rect(button.transform,"ActionCurrencyIcon",new Vector2(start,.08f),new Vector2(start+.15f,.48f),Vector2.zero,Vector2.zero);
            value=Rect(button.transform,"ActionPriceValue",new Vector2(start+.175f,.05f),new Vector2(start+.175f+numberWidth,.47f),Vector2.zero,Vector2.zero);
            value.gameObject.SetActive(true);
            var amount=Label(value,"Price",digits,17,emerald?Green:Gold,TextAlignmentOptions.Center);
            amount.margin=Vector4.zero;
        }
        icon.gameObject.SetActive(true);
        var img=ImageAt(icon,Color.white,Icon(emerald));
        img.preserveAspect=true;img.raycastTarget=false;
    }
    public static void Panel(GameObject g)
    {
        if(g==null)return;
        var img=g.GetComponent<Image>();if(img==null)img=g.AddComponent<Image>();
        img.sprite=Frame();img.type=Image.Type.Sliced;img.color=Color.white;
    }
    public static void StyleText(TMP_Text t,float size,Color c,TextAlignmentOptions align)
    {
        if(t==null)return;
        t.color=c;t.alignment=align;t.enableAutoSizing=true;t.fontSizeMin=Mathf.Max(10,size*.60f);t.fontSizeMax=size;t.fontSize=size;
        t.raycastTarget=false;t.margin=new Vector4(3,1,3,1);
    }
    public static TMP_Text Label(RectTransform parent,string name,string text,float size,Color c,TextAlignmentOptions align=TextAlignmentOptions.Center)
    {
        var t=parent.GetComponent<TextMeshProUGUI>();
        var label=t!=null?t:parent.gameObject.AddComponent<TextMeshProUGUI>();
        if(Font!=null)label.font=Font;
        label.text=text;StyleText(label,size,c,align);
        return label;
    }
    public static void StyleButton(Button b)
    {
        if(b==null)return;
        var img=b.GetComponent<Image>();
        if(img!=null){img.sprite=Frame(true);img.type=Image.Type.Sliced;img.color=Color.white;b.targetGraphic=img;}
        var c=b.colors;c.normalColor=Color.white;c.highlightedColor=new Color(1f,.94f,.78f);c.pressedColor=new Color(.73f,.64f,.50f);c.selectedColor=c.highlightedColor;c.disabledColor=new Color(.55f,.55f,.55f,.70f);b.colors=c;
        foreach(var t in b.GetComponentsInChildren<TMP_Text>(true))StyleText(t,23,Ivory,TextAlignmentOptions.Center);
    }
    public static Button NewButton(RectTransform r,string caption,Action action)
    {
        ImageAt(r,Color.white,Frame(true),true);
        var b=r.gameObject.AddComponent<Button>();
        var t=Rect(r,"Label",Vector2.zero,Vector2.one,new Vector2(4,2),new Vector2(-4,-2));
        Label(t,"Label",caption,23,Ivory);StyleButton(b);b.onClick.AddListener(()=>action());return b;
    }
    public static Sprite Icon(bool emerald)
    {
        if(emerald)
        {
            var art=EvolutionCardArt.Gem();
            if(art)return art;
            if(gem)return gem;
        }
        else if(coin)return coin;
        const int n=48;var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float a=(x-23.5f)/22,b=(y-23.5f)/22;Color c=Color.clear;
            if(!emerald)
            {
                float r=Mathf.Sqrt(a*a+b*b);
                if(r<1) c=r>.95f?new Color(.32f,.18f,.03f):r>.81f?new Color(1,.82f,.32f):r>.73f?new Color(.61f,.34f,.055f):Color.Lerp(new Color(.66f,.35f,.055f),new Color(1,.83f,.37f),(b+1)*.5f);
                if(r<.64f && (Mathf.Abs(a)<.085f || Mathf.Abs(Mathf.Abs(a)+Mathf.Abs(b)-.42f)<.045f))c=new Color(.98f,.77f,.25f);
            }
            else
            {
                float outline=Mathf.Max(Mathf.Abs(a)*.82f+Mathf.Abs(b)*.50f,Mathf.Abs(b)*.85f+Mathf.Abs(a)*.30f);
                if(outline<.87f) c=outline>.79f?new Color(.025f,.27f,.16f):Mathf.Abs(a)<.33f && Mathf.Abs(b)<.52f?new Color(.38f,.98f,.62f):a+b>0?new Color(.19f,.72f,.40f):new Color(.035f,.43f,.24f);
                if(outline<.79f && b>.25f && a<-.1f)c=new Color(.64f,1,.82f);
            }
            tex.SetPixel(x,y,c);
        }
        tex.Apply();var s=Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),100);
        if(emerald)gem=s;else coin=s;return s;
    }
    static void Currency(TMP_Text text,bool emerald)
    {
        if(text==null)return;var parent=text.transform.parent as RectTransform;if(parent==null)return;
        Panel(parent.gameObject);
        var r=Rect(parent,"CurrencyIcon",new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(5,-10),new Vector2(25,10));
        ImageAt(r,Color.white,Icon(emerald)).preserveAspect=true;r.SetAsLastSibling();
        Place(text.rectTransform,Vector2.zero,Vector2.one,new Vector2(28,0),new Vector2(-4,0));
        StyleText(text,22,emerald?Green:Gold,TextAlignmentOptions.Right);
    }
    public static void Hud(PlayerProgress p)
    {
        Currency(p.goldText,false);Currency(p.emeraldText,true);
        if(p.levelText!=null)
        {
            Place(p.levelText.rectTransform,Vector2.zero,Vector2.one,new Vector2(2,0),new Vector2(-3,0));
            StyleText(p.levelText,21,new Color(.15f,.12f,.07f),TextAlignmentOptions.Right);
        }
    }
    static void Put(TMP_Text t,float x,float y,float w,float h,float size,Color c,TextAlignmentOptions align=TextAlignmentOptions.Left)
    {if(t==null)return;Zone(t.rectTransform,x,y,w,h);StyleText(t,size,c,align);}
    static void Put(Button b,float x,float y,float w,float h)
    {if(b==null)return;Zone(b.transform as RectTransform,x,y,w,h);StyleButton(b);}
    static Button Back(GameObject g){var t=g.transform.Find("BackButton");return t!=null?t.GetComponent<Button>():null;}
    static void Portrait(GameObject g,Sprite sprite,bool show)
    {
        var r=Rect(g.transform,"StaticPortrait",new Vector2(.06f,.29f),new Vector2(.48f,.73f),Vector2.zero,Vector2.zero);
        var img=ImageAt(r,Color.white,UIPortraitTrim.Visible(sprite));img.preserveAspect=true;img.type=Image.Type.Simple;
        r.gameObject.SetActive(show&&sprite!=null);
    }
    public static void HeroCard(HeroPanelController h,Hero hero,bool empty)
    {
        Panel(h.gameObject);
        // The existing panel image is disabled for an empty slot, not its Back button.
        h.GetComponent<Image>().enabled=!empty;
        var back=Back(h.gameObject);
        if(back!=null)
        {
            StyleButton(back);
            var list=h.heroListPanel!=null?h.heroListPanel.transform as RectTransform:null;
            if(list!=null && empty)
            {
                // Directly to the left of the list, flush to its edge, even in empty-slot mode.
                var corners=new Vector3[4];list.GetWorldCorners(corners);
                var own=h.transform as RectTransform;
                var local=own.InverseTransformPoint(corners[1]);
                var rect=back.transform as RectTransform;
                rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=new Vector2(1,1);
                rect.sizeDelta=new Vector2(100,30);
                rect.localPosition=new Vector3(local.x,local.y,0);
            }
            else Place(back.transform as RectTransform,new Vector2(0,1),new Vector2(0,1),new Vector2(-100,-34),new Vector2(0,-4));
        }
        if(h.heroListPanel!=null)
        {
            Panel(h.heroListPanel);
            foreach(var b in h.heroListPanel.GetComponentsInChildren<Button>(true))
            {
                StyleButton(b);
                Hero listed=b.name=="BowMasterListButton"?h.bowMaster:b.name=="VictoriaListButton"?h.victoria:b.name=="CrossbowmanListButton"?h.crossbowman:b.name=="FireMageListButton"?h.fireMage:b.name==BeastMaster.Title+"ListButton"?h.beastHero:b.name==ShadowMage.Title+"ListButton"?h.shadeCasterHero:b.name==Necromancer.Title+"ListButton"?h.necroHero:b.name==VoidSummoner.Title+"ListButton"?h.voidHero:b.name==StormMage.Name+"ListButton"?h.stormMage:b.name==IceMageSetup.Name+"ListButton"?h.iceMage:SupportHeroSetup.FindByButton(b.name);
                if(listed==null)continue;
                var r=Rect(b.transform,"ListPortrait",new Vector2(0,0),new Vector2(.19f,1),new Vector2(8,3),new Vector2(-3,-3));
                var image=ImageAt(r,Color.white,listed.IsBeast?BeastArt.Portrait(listed.Pack.Stage):listed.IsShadeCaster?UmbraArt.Form(listed.ShadeCaster.Stage,false):listed.IsNecro?GraveArt.Form(listed.Necro.Stage,false):listed.IsVoid?RiftArt.Portrait(true,listed.VoidUnit.Stage):listed.IsStorm?RiftArt.Portrait(false,listed.Storm.Stage):UIPortraitTrim.Visible(listed.readySprite!=null?listed.readySprite:listed.BaseReady));image.preserveAspect=true;image.type=Image.Type.Simple;
                var t=b.GetComponentInChildren<TMP_Text>(true);
                if(t!=null)
                {
                    // Use the actual clean hero name: the authored Crossbowman
                    // label contained a trailing newline, moving it above centre.
                    t.text=listed.heroName.Trim();
                    Place(t.rectTransform,new Vector2(.22f,0),Vector2.one,Vector2.zero,new Vector2(-8,0));
                    StyleText(t,23,Ivory,TextAlignmentOptions.Center);
                    t.margin=Vector4.zero;
                }
            }
        }
        Portrait(h.gameObject,hero==null?null:hero.IsBeast?BeastArt.Portrait(hero.Pack.Stage):hero.IsShadeCaster?UmbraArt.Form(hero.ShadeCaster.Stage,false):hero.IsNecro?GraveArt.Form(hero.Necro.Stage,false):hero.IsVoid?RiftArt.Portrait(true,hero.VoidUnit.Stage):hero.IsStorm?RiftArt.Portrait(false,hero.Storm.Stage):hero.readySprite,!empty);
        Put(h.heroNameText,.04f,.73f,.46f,.12f,25,Gold,TextAlignmentOptions.Center);
        if(h.heroDamageText!=null)h.heroDamageText.gameObject.SetActive(false);
        HeroStatRows(h,hero,empty);
        SpellCosts(h,hero,empty);
        var magic=h.transform.Find("FireMageUltimateInfo");
        if(magic!=null)magic.gameObject.SetActive(false);
        Put(h.heroLevelText,.53f,.20f,.41f,.11f,18,Gold,TextAlignmentOptions.Center);
        Put(h.evolutionButton,.06f,.17f,.41f,.12f);
        Put(h.installButton,.06f,.04f,.41f,.12f);
        Put(h.upgradeButton,.53f,.04f,.41f,.15f);
        if(h.upgradeCostText!=null)h.upgradeCostText.gameObject.SetActive(false);
    }
    static void SpellCosts(HeroPanelController panel,Hero h,bool empty)
    {
        var block=Rect(panel.transform,"SpellCosts",new Vector2(.51f,.307f),new Vector2(.96f,.497f),Vector2.zero,Vector2.zero);
        block.gameObject.SetActive(!empty&&h!=null);
        if(empty||!h)return;
        if(h.IsBeast){block.gameObject.SetActive(false);return;}
        int count=0;
        void Entry(int icon,float mana,float seconds,Sprite custom=null){
            float y=.677f-.329f*count;
            var row=Rect(block,"Spell"+count++,new Vector2(0,y),new Vector2(1,y+.315f),Vector2.zero,Vector2.zero);
            row.gameObject.SetActive(true);
            ImageAt(row,new Color(.07f,.108f,.16f));
            RectTransform Slot(string key,float x,float w)=>Rect(row,key,new Vector2(x,.025f),new Vector2(x+w,.975f),Vector2.zero,Vector2.zero);
            var glyph=ImageAt(Slot("Skill",.006f,.146f),Color.white,custom?custom:icon>=0?RiftArt.Icon(icon):null);
            glyph.preserveAspect=true;glyph.enabled=icon>=0;
            ImageAt(Slot("Drop",.174f,.12f),Color.white,RiftArt.Icon(3)).preserveAspect=true;
            ImageAt(Slot("Clock",.543f,.12f),Color.white,RiftArt.Icon(2)).preserveAspect=true;
            Label(Slot("Mana",.298f,.237f),"Mana",mana<0?"—":mana.ToString("0.##"),16,new Color(.54f,.82f,1),TextAlignmentOptions.Left);
            Label(Slot("Cooldown",.67f,.325f),"Cooldown",seconds<0?"—":seconds.ToString("0.##").Replace('.',',')+" с",16,Ivory,TextAlignmentOptions.Left);
        }
        if(h.IsShadeCaster&&h.ShadeCaster){
            Entry(13,h.ShadeCaster.Mana,ShadowMage.Cooldown);
            Entry(12,0,ShadowMage.Period);
        }else if(h.IsNecro&&h.Necro){
            Entry(9,0,Necromancer.Period);
            if(h.Necro.Stage==1)Entry(11,h.Necro.Mana,Necromancer.Cooldown);
        }else if(h.IsVoid&&h.VoidUnit){
            Entry(12,VoidSummoner.Mana,VoidSummoner.Cooldown);
            Entry(10,0,h.VoidUnit.Interval);
            if(h.VoidUnit.Stage==2)Entry(13,0,VoidSummoner.EchoInterval);
        }else if(h.IsStorm&&h.Storm)Entry(h.Storm.Stage==3?6:5,h.Storm.Mana,h.Storm.Cooldown);
        else if(h.IsIceMage&&h.Ice)Entry(7,h.Ice.Stats.Mana,h.Ice.Stats.Cooldown,FrostArt.Fx(h.Ice.Stage==1||h.Ice.Stage==2?4:3));
        else if(h.IsFireMage&&h.FireMagic)Entry(0,h.FireMagic.ManaFor(h.fireActiveEvolution),h.FireMagic.CooldownFor(h.fireActiveEvolution),h.fireActiveEvolution==4?h.FireMagic.dragonSprite:h.FireMagic.meteorSprite);
        else if(h.IsThunder)Entry(h.crossbowActiveEvolution==4?11:4,ThunderCombat.ManaFor(h.crossbowActiveEvolution),ThunderCombat.CooldownFor(h.crossbowActiveEvolution));
        else if(h.IsSupport&&h.Support&&h.Support.stage==2)Entry(14,h.Support.ManaCost,SupportHero.Cooldown,h.Support.IsGold?Icon(false):SupportMarkVisual.Book());
        else if(h.ultimateUnlocked&&h.evolution1Purchased)Entry(1,0,h.ultimateCooldown);
        if(count==0)Entry(-1,-1,-1);
        for(int i=count;i<block.childCount;i++)block.GetChild(i).gameObject.SetActive(false);
    }
    static void HeroStatRows(HeroPanelController panel,Hero hero,bool empty)
    {
        var block=Rect(panel.transform,"HeroStatRows",new Vector2(.51f,.50f),new Vector2(.96f,.76f),Vector2.zero,Vector2.zero);
        block.gameObject.SetActive(!empty && hero!=null);
        if(empty||hero==null)return;
        string[] names={(hero.IsStorm||hero.IsFireMage||hero.IsIceMage||hero.IsThunder)?"Маг. урон":"Урон","Интервал атаки"};
        string[] values={Mathf.RoundToInt(hero.EffectiveDamage).ToString(),hero.EffectiveAttackCooldown.ToString("0.##")+" с"};
        if(hero.IsBeast){
            names[0]="Урон медведя";values[0]=hero.Pack.Power(0).ToString();
            names[1]=hero.Pack.Stage==0?"Интервал атаки":hero.Pack.Stage==1?"Урон кабана":"Кабан / ястреб";
            values[1]=hero.Pack.Stage==0?"1 с":hero.Pack.Power(1).ToString()+(hero.Pack.Stage==2?" / "+hero.Pack.Power(2):"");
        }else if(hero.IsShadeCaster&&hero.ShadeCaster){
            names[0]="Крик за 0,25 с";names[1]="Поглощение";
            values[0]=(hero.ShadeCaster.Stage+1)+"% ХП";values[1]=hero.ShadeCaster.Stage==0?"1 цель":"3 цели";
            if(hero.ShadeCaster.Stage>0){names[1]="ХП и урон союз.";values[1]=(hero.ShadeCaster.Ratio*100).ToString("0.#")+"%";}
        }else if(hero.IsNecro&&hero.Necro){
            names[0]="ХП мечника";names[1]="Урон мечника";
            values[0]=hero.Necro.Health(false).ToString();values[1]=hero.Necro.Damage(false).ToString();
        }else if(hero.IsVoid&&hero.VoidUnit){
            names[0]="ХП копии";names[1]="Урон копии";
            values[0]=hero.VoidUnit.HP.ToString("0");values[1]=hero.VoidUnit.Power.ToString("0");
        }
        bool supportOnly=hero.IsSupport&&hero.Support!=null;
        if(supportOnly){names[0]=hero.Support.IsGold?"Бонус золота":"Бонус опыта";values[0]="+"+(hero.Support.Bonus*100).ToString("0.##")+"%";}
        bool countBoss=supportOnly&&hero.Support.IsGold&&hero.Support.owned2;
        if(countBoss){names[1]="Призыв босса";values[1]=hero.Support.pendingBoss>0?"Готов":hero.Support.casts+"/"+SupportHero.CastsPerBoss;}
        for(int i=0;i<2;i++)
        {
            float y=.54f-i*.49f;
            var row=Rect(block,"Stat"+i,new Vector2(0,y),new Vector2(1,y+.43f),Vector2.zero,Vector2.zero);
            row.gameObject.SetActive(!supportOnly||i==0||countBoss);
            if(!row.gameObject.activeSelf)continue;
            ImageAt(row,i==0?new Color(.12f,.16f,.20f):new Color(.085f,.12f,.16f));
            var key=Rect(row,"Label",new Vector2(.025f,.05f),new Vector2(.62f,.95f),Vector2.zero,Vector2.zero);
            var val=Rect(row,"Value",new Vector2(.64f,.05f),new Vector2(.975f,.95f),Vector2.zero,Vector2.zero);
            Label(key,"Label",names[i],17,Ivory,TextAlignmentOptions.Left);
            Label(val,"Value",values[i],19,Gold,TextAlignmentOptions.Right);
        }
    }
    public static void CastleCard(CastleUpgradePanelController p)
    {
        Panel(p.gameObject);Put(Back(p.gameObject),.02f,.89f,.24f,.10f);
        Put(p.titleText,.27f,.81f,.70f,.12f,25,Gold,TextAlignmentOptions.Center);
        var sr=p.castle!=null?p.castle.GetComponent<SpriteRenderer>():null;
        if(sr==null && p.castle!=null)sr=p.castle.GetComponentInChildren<SpriteRenderer>();
        Portrait(p.gameObject,sr!=null?sr.sprite:null,true);
        Put(p.levelText,.52f,.55f,.43f,.12f,18,Gold);
        if(p.castle!=null)
        {
            var r=Rect(p.transform,"CastleStats",new Vector2(.52f,.30f),new Vector2(.96f,.54f),Vector2.zero,Vector2.zero);
            var t=Label(r,"CastleStats","Здоровье: "+p.castle.maxHealth.ToString("0")+"\nМана: "+p.castle.maxMana.ToString("0"),18,Ivory,TextAlignmentOptions.Left);
        }
        if(p.costText!=null)p.costText.gameObject.SetActive(false);
        Put(p.upgradeButton,.53f,.04f,.41f,.15f);
    }
    public static void ArcherCard(CityArcherPanelController p)
    {
        Panel(p.gameObject);Put(Back(p.gameObject),.02f,.89f,.24f,.10f);
        Put(p.titleText,.26f,.78f,.71f,.19f,23,Gold,TextAlignmentOptions.Center);
        var unit=p.manager!=null && p.manager.cityArcherPrefab!=null?p.manager.cityArcherPrefab.GetComponent<CityArcherUnit>():null;
        Portrait(p.gameObject,unit!=null?unit.readySprite:null,true);
        Put(p.levelText,.51f,.66f,.47f,.10f,17,Gold);
        Put(p.countText,.51f,.54f,.47f,.10f,17,Ivory);
        Put(p.damageText,.51f,.42f,.47f,.10f,17,Ivory);
        Put(p.attackSpeedText,.51f,.28f,.47f,.13f,17,Ivory);
        if(p.costText!=null)p.costText.gameObject.SetActive(false);
        Put(p.actionButton,.53f,.04f,.41f,.15f);
        var install=p.transform.Find("InstallButton");if(install!=null)Put(install.GetComponent<Button>(),.06f,.04f,.41f,.11f);
    }
    public static void Pause(GameObject g)
    {
        if(g==null)return;
        var r=g.transform as RectTransform;if(r==null)return;
        Place(r,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        var canvas=g.GetComponent<Canvas>();if(canvas==null)canvas=g.AddComponent<Canvas>();
        canvas.overrideSorting=true;canvas.sortingOrder=31000;
        if(g.GetComponent<GraphicRaycaster>()==null)g.AddComponent<GraphicRaycaster>();
        ImageAt(r,new Color(0,0,0,.63f),null,true);
        var frame=Rect(r,"PauseFrame",new Vector2(.28f,.38f),new Vector2(.72f,.64f),Vector2.zero,Vector2.zero);
        ImageAt(frame,Color.white,Frame(),true);frame.SetAsFirstSibling();
        Label(Rect(frame,"PauseTitle",new Vector2(.08f,.65f),new Vector2(.92f,.93f),Vector2.zero,Vector2.zero),"PauseTitle","ПАУЗА",32,Gold);
        string[] ids={"MenuButton","RestartButton","ContinueButton"};
        for(int i=0;i<ids.Length;i++)
        {
            var t=r.Find(ids[i]);if(t==null)continue;
            Put(t.GetComponent<Button>(),.30f+.137f*i,.43f,.128f,.075f);t.SetAsLastSibling();
        }
    }
}
