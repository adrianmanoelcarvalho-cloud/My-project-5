using UnityEngine;

public partial class Fighter
{
    bool story;
    int storyStep,storyLine;
    string StoryKey=>lyra?"GFZ.Story.Lyra.1":"GFZ.Story.Kael.1";

    readonly struct StoryDialogueLine
    {
        public readonly string speaker,text;
        public StoryDialogueLine(string speaker,string text){this.speaker=speaker;this.text=text;}
    }

    static readonly StoryDialogueLine[] Arrival={
        new("Narrador","A Ilha Astral permanece em silêncio desde que uma luz desconhecida surgiu sob as montanhas."),
        new("Iria · batedora","Os Screl saíram das cavernas. Eles estão protegendo alguma coisa perto da passagem."),
        new("Iria · batedora","Abra caminho pela patrulha. Observe as esquivas e use Z para recuperar energia entre os ataques.")
    };
    static readonly StoryDialogueLine[] Passage={
        new("Iria · batedora","A patrulha recuou. Você ouviu esse pulso? Ele veio das pedras do outro lado."),
        new("Narrador","Uma segunda criatura bloqueia o caminho. Sua postura muda a cada investida."),
        new("Iria · batedora","Defenda com X no instante do impacto ou esquive com Q. Precisamos chegar à passagem.")
    };
    static readonly StoryDialogueLine[] Discovery={
        new("Narrador","Com a passagem livre, um brilho âmbar aparece entre as rochas. O pulso volta a vibrar."),
        new("Iria · batedora","Isso explica a agitação dos Screl. Há energia vindo do interior da ilha."),
        new("Narrador","Fim da parte inicial. A jornada na Ilha Astral continua.")
    };
    StoryDialogueLine[] StoryLines=>storyStep==0?Arrival:storyStep==2?Passage:Discovery;

    void StartStory()
    {
        if(sector!=0)SelectSector(0);
        int checkpoint=PlayerPrefs.GetInt(StoryKey,0);
        if(checkpoint!=2&&checkpoint!=4)checkpoint=0;
        Begin(false);
        story=true;storyStep=checkpoint;storyLine=0;
        SetMode(ScreenMode.Story);
    }

    void AdvanceStory()
    {
        if(++storyLine<StoryLines.Length)return;
        storyLine=0;
        if(storyStep==4){ReturnMenu();return;}
        if(storyStep==0){storyStep=1;}
        else{
            storyStep=3;
            wave=1;
            Spawn();
        }
        SetMode(ScreenMode.Playing);
    }

    void FinishStoryFight()
    {
        Hero.hp=Mathf.Min(Hero.stats.hp,Hero.hp+Hero.stats.hp*.35f);
        Hero.energy=Mathf.Min(Hero.stats.energy,Hero.energy+Hero.stats.energy*.35f);
        storyStep=storyStep==1?2:4;
        storyLine=0;
        PlayerPrefs.SetInt(StoryKey,storyStep);
        PlayerPrefs.Save();
        SetMode(ScreenMode.Story);
    }

    GUIStyle dialogueStyle;
    void DrawStory()
    {
        LoadMenu();
        var line = StoryLines[storyLine];
        dialogueStyle ??= new GUIStyle(caption) { wordWrap=true, fontSize=24, alignment=TextAnchor.UpperLeft };
        dialogueStyle.normal.textColor=White;
        float y = 432+43*(1-Ease(openedAt,.32f));
        Fill(0,0,1280,720,new Color(.01f,.025f,.06f,.22f));
        Fill(0,y,1280,290,Night);
        Paint(streak,new Rect(58,y-21,438,46),Amber);
        Type(new Rect(89,y-22,383,47),"CAPÍTULO 1    /    ECOS DA ILHA ASTRAL",20,Night,true);
        Type(new Rect(75,y+35,1100,50),line.speaker,32,Blue,true);
        GUI.Label(new Rect(76,y+93,1121,87),line.text,dialogueStyle);
        Type(new Rect(76,y+193,470,43),$"{storyLine+1} / {StoryLines.Length}      •      Esc   Menu",18,Frost);
        bool last = storyStep==4 && storyLine==StoryLines.Length-1;
        if(ActionButton(new Rect(934,y+189,260,49),last?"CONCLUIR   [ENTER]":"CONTINUAR   [ENTER]",true)){
            AdvanceStory();
            return;
        }
        if(storyStep==4 && storyLine==0 && ActionButton(new Rect(650,y+189,260,49),"REINICIAR CAPÍTULO")){
            PlayerPrefs.DeleteKey(StoryKey);PlayerPrefs.Save();StartStory();
        }
    }
}
