using UnityEngine;

public partial class Fighter
{
    static readonly Color Gold=new(1,.76f,.27f),Blue=new(.21f,.8f,1),White=new(.94f,.96f,1),
        Ink=new(.027f,.043f,.086f,.94f),Pale=new(.65f,.75f,.88f),Red=new(1,.31f,.32f);
    GUIStyle label;
    static void Fill(float x,float y,float w,float h,Color color)
    {
        GUI.color=color;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void Text(float x,float y,float w,string text,int size,Color c,TextAnchor align=TextAnchor.MiddleLeft)
    {
        label.fontSize=size;label.alignment=align;label.normal.textColor=c;
        GUI.Label(new Rect(x,y,w,size+14),text,label);
    }
    void Bar(float x,float y,float w,float value,float max,Color color)
    {
        Fill(x,y,w,10,new Color(.17f,.21f,.28f));Fill(x,y,w*Mathf.Clamp01(value/max),10,color);
    }
    void OnGUI()
    {
        if(save==null||!rig)return;
        if(label==null){
            label=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,wordWrap=false};
        }
        float s=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        if(s<=0)return;
        var prev=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-s*1280)/2,(Screen.height-s*720)/2,0),Quaternion.identity,new Vector3(s,s,1));
        try {
            if(mode==ScreenMode.Playing) Hud();
            else if(mode==ScreenMode.Story) DrawStory();
            else DrawDuelMenu();
        } finally {
            GUI.matrix=prev;
        }
    }
    static readonly string[] Goals={"Vitórias","Vitórias","Combo","Metros de voo","Aparos","KOs transformado","Ondas vencidas","Dano em treino"};
    void Upgrade(){Hero?.Refresh();Save();}
    static readonly string[] DuelNames={"01   Clássica","02   Impacto","03   Titânio","04   Pulso"};
    int duelStyle;
    Texture2D[] duelFrames;
    Texture2D kaelFace,lyraFace,lifeStrip,mintStrip,kiStrip,damageStrip,cell;
    float trailHealth;
    int lastHudFrame=-1;

    void LoadDuelHud()
    {
        if(duelFrames!=null)return;
        duelStyle=Mathf.Clamp(PlayerPrefs.GetInt("GFZ.duelStyle",2),0,DuelNames.Length-1);
        duelFrames=new Texture2D[DuelNames.Length];
        for(int i=0;i<duelFrames.Length;i++)duelFrames[i]=Resources.Load<Texture2D>("Duel/Frame"+i);
        kaelFace=Resources.Load<Texture2D>("Duel/Kael");
        lyraFace=Resources.Load<Texture2D>("Duel/Lyra");
        lifeStrip=Resources.Load<Texture2D>("Duel/Life");
        mintStrip=Resources.Load<Texture2D>("Duel/Mint");
        kiStrip=Resources.Load<Texture2D>("Duel/Ki");
        damageStrip=Resources.Load<Texture2D>("Duel/Trail");
        cell=Resources.Load<Texture2D>("Duel/Cell");
    }

    static void DrawStrip(Texture2D texture,float x,float y,float width,float height,float fraction)
    {
        fraction=Mathf.Clamp01(fraction);
        if(fraction<=0)return;
        GUI.DrawTextureWithTexCoords(new Rect(x,y,width*fraction,height),texture,new Rect(0,0,fraction,1));
    }

    void DrawDuelHud()
    {
        LoadDuelHud();
        var hero=Hero;
        float hp=Mathf.Clamp01(hero.hp/Mathf.Max(1f,hero.stats.hp));
        float ki=Mathf.Clamp01(hero.energy/Mathf.Max(1f,hero.stats.energy));
        float xp=save.level>=50?1:Mathf.Clamp01(save.xp/save.Next);
        if(lastHudFrame!=Time.frameCount){
            trailHealth=lastHudFrame==Time.frameCount-1?Mathf.Max(hp,trailHealth-Time.deltaTime*.48f):hp;
            lastHudFrame=Time.frameCount;
        }
        bool pulse=duelStyle==3;
        float y=duelStyle==0?22:pulse?29:25;
        float height=pulse?9:duelStyle==2?18:15;
        GUI.BeginGroup(new Rect(22,19,550,134));
        GUI.DrawTexture(new Rect(0,0,540,104),duelFrames[duelStyle]);
        var face=lyra?lyraFace:kaelFace;
        if(pulse)GUI.DrawTexture(new Rect(0,0,108,100),face);
        else GUI.DrawTextureWithTexCoords(new Rect(12,14,96,53),face,new Rect(.19f,.25f,.68f,.4f));
        if(trailHealth>hp)DrawStrip(damageStrip,109,y,394,height,trailHealth);
        if(hp<.2f)GUI.color=new Color(1,.65f+.3f*Mathf.Sin(Time.time*7),.65f);
        DrawStrip(pulse?mintStrip:lifeStrip,109,y,394,height,hp);
        GUI.color=Color.white;
        if(duelStyle==0)DrawStrip(kiStrip,111,44,287,10,ki);
        else{
            float step=duelStyle==1?51:duelStyle==2?27:31;
            for(int i=0;i<5;i++){
                float x=113+i*step;
                float top=duelStyle==2?48:46;
                float size=duelStyle==2?25:12;
                GUI.color=new Color(.19f,.25f,.34f);
                GUI.DrawTexture(new Rect(x,top,step+1,size),cell);
                GUI.color=new Color(1,.85f,.16f);
                DrawStrip(cell,x,top,step+1,size,ki*5-i);
            }
            GUI.color=Color.white;
        }
        if(duelStyle==1||duelStyle==2){
            for(int i=0;i<6;i++){
                GUI.color=new Color(.35f,1,.52f);
                DrawStrip(cell,139+i*23,8,23,12,xp*6-i);
            }
            GUI.color=Color.white;
        }else Bar(126,duelStyle==0?57:68,152,xp,1,Blue);
        float levelX=pulse?3:duelStyle==1?48:15;
        Fill(levelX,68,43,29,Ink);
        Text(levelX,61,43,save.level.ToString(),25,Gold,TextAnchor.MiddleCenter);
        Fill(10,104,482,26,Ink);
        Text(18,102,285,(lyra?"LYRA VOSS":"KAEL ARDEN")+"  /  "+Moves.Forms[hero.form],14,White);
        Text(301,102,180,$"{hero.hp:0} HP    {hero.energy:0} KI",14,Gold,TextAnchor.MiddleRight);
        GUI.EndGroup();
    }

    void Hud()
    {
        var h=Hero;
        if(Event.current.type==EventType.Repaint) DrawDuelHud();
        Fill(572,24,330,40,Ink);
        Text(572,28,330,story?"CAPÍTULO 1   /   "+(storyStep==1?"PATRULHA":"PASSAGEM"):SectorName+"   /   "+(training?"TREINO":wave%4==0?"FINAL":"ONDA "+((wave-1)%4+1)+" DE 4"),17,White,TextAnchor.MiddleCenter);
        if(messageTime>0)Text(280,153,720,message,20,Gold,TextAnchor.MiddleCenter);
        if(h.combo>1)Text(42,163,280,h.combo+"  ACERTOS",27,Gold);
        if(rival!=null)Bar(440,212,400,pressure,1,Blue);
        for(int i=1;i<4;i++){
            var e=team[i];if(e==null||!e.Alive)continue;
            int y=24+(i-1)*72;
            Fill(912,y,342,64,Ink);
            Text(927,y+2,322,(e==h.target&&locked?"ALVO   /   ":"")+EnemyLabel(e.role)+"    "+Mathf.CeilToInt(e.hp),16,White);
            Bar(928,y+39,310,e.hp,e.stats.hp,Red);
        }
        foreach(var r in sparks)if(r.life>0&&r.label!=null){
            var p=gameCamera.WorldToViewportPoint(r.pos+Vector3.up*(1.4f-r.life*3));
            if(p.z>0)Text((p.x-.5f)*Screen.width/GUI.matrix.m00+600,(.5f-p.y)*Screen.height/GUI.matrix.m11+360,80,r.label,23,Gold,TextAnchor.MiddleCenter);
        }
        Fill(145,646,990,49,Ink);
        Text(145,654,990,"Q  Esquiva     E  Teleporte     X  Defesa     Z  Energia     R  Rajada     G  Especial     T  Forma     P  Pausa",15,White,TextAnchor.MiddleCenter);
    }
}
