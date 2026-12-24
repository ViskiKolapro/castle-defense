using UnityEngine;

// A single small atlas for objects held by heroes. The atlas contains parts,
// never frames. Their pose and trajectory are evaluated in HeroMotion.
internal static class HeroItems
{
    internal enum Item { Arrow, Bolt, Feather, Flame, Frost, Gold, Book, Page, Spark, Light }
    const int N=32,Count=10;
    static readonly Sprite[] icons=new Sprite[Count];
    static Texture2D sheet;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear()
    {
        for(int j=0;j<icons.Length;j++)
        {
            if(icons[j])Object.Destroy(icons[j]);
            icons[j]=null;
        }
        if(sheet)Object.Destroy(sheet);
        sheet=null;
    }
    internal static Sprite Get(Item item)
    {
        if(!sheet)Build();
        return icons[(int)item];
    }
    static Color32 C(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
    static void Build()
    {
        var px=new Color32[N*N*Count];
        int item=0;
        void Dot(int x,int y,int c)
        {
            if(x>=0&&x<N&&y>=0&&y<N)px[(y*Count+item)*N+x]=C(c);
        }
        void RectInk(int x,int y,int w,int h,int color)
        {
            for(int i=x;i<x+w;i++)for(int j=y;j<y+h;j++)Dot(i,j,color);
        }
        for(item=0;item<2;item++)
        {
            int shaft=item==0?0xf0ba67:0x9da4c1;
            RectInk(2,14,24,4,0x331a12);RectInk(2,16,24,1,shaft);
            for(int x=0;x<7;x++)
            {
                int h=5-(x*5/6);
                RectInk(24+x,15-h,1,2*h+2,0x24151d);
                if(x>0&&x<6)RectInk(24+x,16-h,1,2*h,x<4?0xabc5dd:0xf6faff);
                int shift=x/2;
                RectInk(1+x,11+shift,2,10-shift*2,0x302039);
                RectInk(1+x,12+shift,1,8-shift*2,item==0?0xf4dfaa:0xef8145);
            }
        }
        item=(int)Item.Feather;
        for(int y=2;y<31;y++)
        {
            int x=10+y/4,w=Mathf.RoundToInt(6*Mathf.Sin(Mathf.PI*(y-2)/29f));
            RectInk(x-w,y,w*2+1,1,0x142450);
            if(w>0)RectInk(x-w+1,y,w,1,0x358eff);
            if(w>1&&y!=17&&y!=22)RectInk(x+1,y,w-1,1,0x86f6ff);
            Dot(x,y,0xf1ffff);
        }
        item=(int)Item.Flame;
        for(int y=1;y<31;y++)
        {
            int x=15+Mathf.RoundToInt(2*Mathf.Sin(.40f*y));
            int w=y<13?Mathf.RoundToInt(Mathf.Sqrt(144-(13-y)*(13-y))):Mathf.RoundToInt(12*(30-y)/17f);
            RectInk(x-w,y,2*w+1,1,0x9c2113);
            if(w>1)RectInk(x-w+1,y,2*w-1,1,0xff4c0c);
            if(w>3&&y<24)RectInk(x-w+3,y,2*w-5,1,0xffb510);
            if(w>6&&y<17)RectInk(15-(w-6),y,2*(w-6)+1,1,0xfff599);
        }
        item=(int)Item.Frost;
        for(int y=1;y<31;y++)
        {
            int w=Mathf.RoundToInt(9f*(1-Mathf.Abs(y-15.5f)/15));
            RectInk(15-w,y,2*w+2,1,0x123664);
            if(w>0){RectInk(16-w,y,w,1,0x8bfaff);RectInk(16,y,w,1,0x3b95ed);}
            Dot(15,y,0xffffff);
        }
        item=(int)Item.Gold;
        for(int x=0;x<N;x++)for(int y=0;y<N;y++)
        {
            float r=new Vector2(x-15.5f,y-15.5f).magnitude;
            if(r<15)Dot(x,y,r>13?0x532811:r>10?0xffed86:r>8?0xbb660c:0xffb21e);
        }
        RectInk(14,9,4,14,0xffef90);RectInk(10,14,12,4,0xffef90);
        item=(int)Item.Book;
        for(int x=0;x<N;x++)
        {
            int d=Mathf.Min(x,31-x),rise=d<4?1:d<11?3:d<14?2:0;
            RectInk(x,4+rise,1,19,0x291932);
            if(d<2)continue;
            RectInk(x,6+rise,1,16,0x9647c7);
            RectInk(x,8+rise,1,14,d<14?0xffeabc:0xd69954);
            if(d>3&&d<13)for(int y=12;y<21;y+=4)Dot(x,y+rise,0x975e42);
        }
        item=(int)Item.Page;
        RectInk(0,7,32,18,0xb98a5c);RectInk(1,9,30,15,0xfff6d9);
        for(int y=12;y<23;y+=4)RectInk(5,y,21,1,0xb78c6c);
        for(int x=0;x<N;x++)for(int y=0;y<N;y++)
        {
            float dx=Mathf.Abs(x-15.5f),dy=Mathf.Abs(y-15.5f);
            item=(int)Item.Spark;
            if(dx*dy<8 && dx+dy<15)Dot(x,y,0xffffff);
            item=(int)Item.Light;
            float light=Mathf.Clamp01(1-(dx*dx+dy*dy)/245);
            px[(y*Count+item)*N+x]=new Color32(255,255,255,(byte)(240*light*light));
        }
        sheet=new Texture2D(N*Count,N,TextureFormat.RGBA32,false)
            {filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,name="Objects in hand"};
        sheet.SetPixels32(px);sheet.Apply(false,true);
        for(int i=0;i<Count;i++)icons[i]=Sprite.Create(sheet,new Rect(i*N,0,N,N),Vector2.one*.5f,N,0,SpriteMeshType.FullRect);
    }
}
