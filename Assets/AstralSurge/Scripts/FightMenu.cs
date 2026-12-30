using UnityEngine;

public partial class Fighter
{
    static readonly Color Gold=new(1,.76f,.27f),Blue=new(.21f,.8f,1),White=new(.94f,.96f,1),
        Ink=new(.027f,.043f,.086f,.94f),Pale=new(.65f,.75f,.88f),Red=new(1,.31f,.32f);
    GUIStyle label,button;
    static void Fill(float x,float y,float w,float h,Color color)
    {
        GUI.color=color;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void Text(float x,float y,float w,string text,int size,Color c,TextAnchor align=TextAnchor.MiddleLeft)
    {
        label.fontSize=size;label.alignment=align;label.normal.textColor=c;
        GUI.Label(new Rect(x,y,w,size+14),text,label);
    }
    bool Button(float x,float y,float w,string text,bool primary=false)
    {
        Rect r=new(x,y,w,40);
        bool over=r.Contains(Event.current.mousePosition);
        Fill(x,y,w,40,over?Blue:primary?Gold:new Color(.12f,.18f,.29f));
        button.normal.textColor=over||primary?Ink:White;
        button.hover.textColor=Ink;button.active.textColor=Ink;
        return GUI.Button(r,text,button);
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
            button=new GUIStyle{fontSize=16,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        }
        float s=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        if(s<=0)return;
        var prev=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-s*1280)/2,(Screen.height-s*720)/2,0),Quaternion.identity,new Vector3(s,s,1));
        if(mode==ScreenMode.Playing){Hud();GUI.matrix=prev;return;}
        bool home=mode==ScreenMode.Menu,dead=mode==ScreenMode.Defeat;
        float x=page==0?54:240,w=page==0?448:800;
        Fill(x,49,w,622,Ink);Fill(x,49,w,4,Gold);
        Text(x+32,74,w-64,"GRAND FIGHTER Z    /    ARENA 01",15,Gold);
        Text(x+32,108,w-64,page switch{1=>"Evolução",2=>"Missões",3=>"Configurações",4=>"Controles",_=>home?"Duelo astral":dead?"Fim da batalha":"Pausa"},34,White);
        x+=32;
        if(page==0){
            Text(x,166,385,(lyra?"Lyra Voss":"Kael Arden")+"    /    Nível "+save.level,22,Blue);
            Bar(x,211,384,save.xp,save.Next,Blue);
            Text(x,225,390,save.level==50?"Nível máximo":$"{save.xp:0} / {save.Next} XP    •    {save.points} pontos de atributo",15,Pale);
            if(home){
                if(Button(x,275,384,"Missão por ondas     [Enter]",true))Begin(false);
                if(Button(x,324,384,"Treino livre     [2]"))Begin(true);
                if(Button(x,373,384,lyra?"Selecionar Kael":"Selecionar Lyra"))Choose();
            }else{
                if(!dead&&Button(x,275,384,"Continuar",true))SetMode(ScreenMode.Playing);
                if(Button(x,324,384,"Recomeçar",dead))Begin(training);
                if(Button(x,373,384,"Voltar ao menu"))ReturnMenu();
            }
            if(Button(x,440,187,"Evolução"))page=1;
            if(Button(x+197,440,187,"Missões"))page=2;
            if(Button(x,489,187,"Configurações"))page=3;
            if(Button(x+197,489,187,"Controles"))page=4;
            Text(x,560,390,"Ascensão Astral   •   Nível 1",16,Gold);
            Text(x,591,390,"Surto Zênite   •   Nível 6",16,save.level>=6?Gold:Pale);
        }else{
            if(page==1){
                Text(x,171,360,"ATRIBUTOS   /   "+save.points+" pontos",16,Blue);
                Text(x+380,171,360,"HABILIDADES   /   "+save.skillPoints+" pontos",16,Blue);
                for(int i=0;i<6;i++){
                    float y=217+i*56;
                    Text(x,y,300,Moves.Attr[i]+"   "+save.attrs[i],16,White);
                    if(Button(x+300,y,44,"+",save.points>0)&&save.Spend(i,false))Upgrade();
                    Text(x+380,y,310,Moves.Skills[i]+"   "+save.skills[i]+"/"+Moves.Caps[i],16,White);
                    if(Button(x+690,y,44,"+",save.skillPoints>0)&&save.Spend(i,true))Upgrade();
                }
            }else if(page==2){
                for(int i=0;i<8;i++){
                    float y=170+i*50;
                    Text(x,y,310,Moves.MissionNames[i],17,White);
                    Text(x+310,y,310,Goals[i]+"  "+Mathf.Min(Moves.Goals[i],save.progress[i]).ToString("0")+"/"+Moves.Goals[i],15,Pale);
                    Text(x+615,y,120,save.done[i]?"Concluída":"+"+Moves.Rewards[i]+" XP",16,save.done[i]?Blue:Gold);
                }
            }else if(page==3){
                rig.sensitivity=Slider(x,175,"Sensibilidade",rig.sensitivity,.03f,.4f);
                rig.distance=Slider(x,233,"Distância da câmera",rig.distance,4,16);
                intensity=Slider(x,291,"Tremor de impacto",intensity,0,1);
                volume=Slider(x,349,"Volume dos efeitos",volume,0,1);
                musicVolume=Slider(x,407,"Volume da música",musicVolume,0,1);
                music.volume=musicVolume*.245f;
                rig.fov=Slider(x,465,"Campo de visão",rig.fov,50,90);
                if(Button(x,523,290,rig.dynamicFov?"FOV dinâmico ligado":"FOV dinâmico desligado"))rig.dynamicFov=!rig.dynamicFov;
                if(Button(x+310,523,290,rig.invert?"Eixo Y invertido":"Eixo Y normal"))rig.invert=!rig.invert;
            }else for(int i=0;i<Keys.Length;i++)Text(x,167+i*38,735,Keys[i],17,i%2==0?White:Pale);
            if(Button(x,590,172,"Voltar")){Save();page=0;}
        }
        GUI.matrix=prev;
    }
    static readonly string[] Goals={"Vitórias","Vitórias","Combo","Metros de voo","Aparos","KOs transformado","Ondas vencidas","Dano em treino"};
    static readonly string[] Keys={
        "WASD    Mover      •      Shift    Correr ou acelerar o voo",
        "Espaço    Pular / subir      •      Espaço no ar ou F    Voar      •      C / Ctrl    Descer",
        "Clique esquerdo    Combo de 4 golpes no chão ou 3 no ar",
        "Clique direito    Golpe pesado ou finalização após o quarto golpe",
        "Q    Esquiva      •      E    Teleporte      •      X    Defender",
        "Apare com X no instante do golpe e clique com o esquerdo para contra-atacar",
        "R    Rajada      •      Segure G    Lança Nova      •      Repita G no choque de feixes",
        "Z    Carregar energia      •      T    Transformar ou voltar à base",
        "Tab / clique central    Travar alvo      •      V    Alternar inimigo",
        "Mouse    Câmera      •      Roda    Zoom      •      Esc / P    Pausa"};
    void Upgrade(){Hero?.Refresh();Save();}
    float Slider(float x,float y,string name,float value,float min,float max)
    {
        Text(x,y,330,name+"    "+value.ToString("0.00"),17,White);
        return GUI.HorizontalSlider(new Rect(x+350,y+10,370,24),value,min,max);
    }
    void Hud()
    {
        var h=Hero;
        Fill(26,24,383,114,Ink);
        Text(43,30,360,(lyra?"LYRA VOSS":"KAEL ARDEN")+"    /    NV "+save.level+"    •    "+Moves.Forms[h.form],16,White);
        Bar(44,68,276,h.hp,h.stats.hp,Gold);Bar(44,94,276,h.energy,h.stats.energy,Blue);
        Text(326,59,80,$"{h.hp:0}",15,Gold);Text(326,85,80,$"{h.energy:0}",15,Blue);
        Bar(44,117,347,save.xp,save.Next,Pale);
        Text(435,27,410,training?"TREINO":"ONDA "+wave,21,White,TextAnchor.MiddleCenter);
        if(messageTime>0)Text(280,153,720,message,20,Gold,TextAnchor.MiddleCenter);
        if(h.combo>1)Text(42,163,280,h.combo+"  ACERTOS",27,Gold);
        if(rival!=null)Bar(440,212,400,pressure,1,Blue);
        for(int i=1;i<4;i++){
            var e=team[i];if(e==null||!e.Alive)continue;
            int y=24+(i-1)*72;
            Fill(912,y,342,64,Ink);
            Text(927,y+2,322,(e==h.target&&locked?"ALVO   /   ":"")+roles[e.role]+"    "+Mathf.CeilToInt(e.hp),16,White);
            Bar(928,y+39,310,e.hp,e.stats.hp,Red);
        }
        foreach(var r in sparks)if(r.life>0&&r.label!=null){
            var p=cam.GetComponent<Camera>().WorldToViewportPoint(r.pos+Vector3.up*(1.4f-r.life*3));
            if(p.z>0)Text((p.x-.5f)*Screen.width/GUI.matrix.m00+600,(.5f-p.y)*Screen.height/GUI.matrix.m11+360,80,r.label,23,Gold,TextAnchor.MiddleCenter);
        }
        Fill(275,646,730,49,Ink);
        Text(275,654,730,"Q  Esquiva     E  Teleporte     X  Defesa     Z  Energia     R  Rajada     G  Especial     T  Forma     P  Pausa",15,White,TextAnchor.MiddleCenter);
    }
}
