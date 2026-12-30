using UnityEngine;
using UnityEngine.InputSystem;

public partial class Fighter
{
    static readonly string[] Tabs = { "EVOLUÇÃO", "MISSÕES", "CONFIGURAÇÕES", "CONTROLES" };
    static readonly string[] Commands = {
        "WASD", "Shift", "Espaço", "F  /  C", "Mouse 1", "Mouse 2", "Q  /  E", "X",
        "R", "G", "Z", "T", "Tab  /  V", "Mouse  /  Roda", "Esc  /  P", "Setas  /  Enter"
    };
    static readonly string[] CommandText = {
        "Mover", "Correr ou acelerar o voo", "Pular ou voar no ar", "Voar / descer (ou Ctrl)",
        "Combo de 4 golpes no chão ou 3 no ar", "Golpe pesado ou finalização",
        "Esquivar / teleportar", "Defender ou aparar antes do impacto",
        "Rajada", "Segurar para Lança Nova. Repetir no choque", "Carregar energia", "Transformar / voltar à base",
        "Travar alvo / trocar inimigo", "Câmera / zoom", "Pausar / continuar", "Navegar / confirmar"
    };
    static readonly string[] MenuDetails = {
        "Enfrente ondas de inimigos e derrote os guardiões de cada arena.",
        "Descubra os ecos da Ilha Astral na jornada de Kael e Lyra.",
        "Pratique combos, voo e técnicas especiais sem limite de tempo.",
        "Distribua seus pontos de atributos e desbloqueie habilidades.",
        "Acompanhe seus objetivos e conquiste recompensas de experiência.",
        "Personalize a câmera, o áudio, as animações e o estilo da HUD.",
        "Consulte os comandos de movimento e as técnicas de combate.",
        "Escolha entre a Ilha Astral e o Vale de Âmbar.",
        "Alterne entre Kael Arden e Lyra Voss. Cada lutador tem seu progresso."
    };
    static readonly Color Night = new(.018f,.042f,.10f,.94f);
    static readonly Color Frost = new(.74f,.85f,.98f);
    static readonly Color Amber = new(1f,.79f,.18f);
    const string MotionSetting = "GFZ.menuReduced";
    Texture2D menuLogo, menuSky, streak, ribbon, glyphs, shade, glow;
    GUIStyle headline, caption, menuDescription, commandDescription;
    DuelPreview preview;
    int menuFocus, previousFocus, currentSky = -1;
    float openedAt, focusAt, skyAt, actorAt;
    bool reducedMotion, menuReady;
    Vector2 lastPointer;
    bool pointerMoved;

    void LoadMenu()
    {
        if (menuReady) return;
        menuReady = true;
        reducedMotion = PlayerPrefs.GetInt(MotionSetting, 0) != 0;
        menuLogo = Resources.Load<Texture2D>("DuelMenu/Logo");
        streak = Resources.Load<Texture2D>("DuelMenu/Streak");
        ribbon = Resources.Load<Texture2D>("DuelMenu/Ribbon");
        glyphs = Resources.Load<Texture2D>("DuelMenu/Glyphs");
        shade = Resources.Load<Texture2D>("DuelMenu/Shade");
        glow = Resources.Load<Texture2D>("DuelMenu/Glow");
        headline = new GUIStyle { font = Resources.Load<Font>("DuelMenu/BarlowSemiCondensed-ExtraBoldItalic"), clipping = TextClipping.Clip };
        caption = new GUIStyle { font = Resources.Load<Font>("DuelMenu/BarlowSemiCondensed-SemiBold"), clipping = TextClipping.Clip };
    }

    void MenuPage(int next)
    {
        if (page == 3) Save();
        page = next;
        menuFocus = 0;
        previousFocus = -1;
        openedAt = focusAt = Time.unscaledTime;
        if (mode != ScreenMode.Menu || page != 0) preview?.Hide();
    }

    void FocusRow(int row)
    {
        if (row == menuFocus) return;
        previousFocus = menuFocus;
        menuFocus = row;
        focusAt = Time.unscaledTime;
    }

    void ChangeFighter()
    {
        Choose();
        actorAt = Time.unscaledTime;
    }

    void ActivateRow(int row)
    {
        if (row >= 3 && row <= 6) { MenuPage(row - 2); return; }
        if (mode == ScreenMode.Menu) {
            switch (row) {
                case 0: Begin(false); break;
                case 1: StartStory(); break;
                case 2: Begin(true); break;
                case 7: SelectSector(1-sector); break;
                case 8: ChangeFighter(); break;
            }
            return;
        }
        if (row == 2) { ReturnMenu(); return; }
        if (row == 0 && mode == ScreenMode.Cleared) { AdvanceSector(); return; }
        if (row == 0 && mode == ScreenMode.Pause) { SetMode(ScreenMode.Playing); return; }
        if (story) StartStory(); else Begin(training);
    }

    void SpendPoint(int index)
    {
        if (save.Spend(index % 6, index >= 6)) Upgrade();
    }

    void ToggleMenuOption(int index, int direction)
    {
        switch (index) {
            case 6: rig.dynamicFov = !rig.dynamicFov; break;
            case 7: rig.invert = !rig.invert; break;
            case 8:
                LoadDuelHud();
                duelStyle = (duelStyle + DuelNames.Length + direction) % DuelNames.Length;
                PlayerPrefs.SetInt("GFZ.duelStyle", duelStyle);
                break;
            case 9:
                reducedMotion = !reducedMotion;
                PlayerPrefs.SetInt(MotionSetting, reducedMotion ? 1 : 0);
                break;
        }
    }

    void AdjustMenuValue(int index,int direction)
    {
        float step = direction * .05f;
        switch (index) {
            case 0: rig.sensitivity = Mathf.Clamp(rig.sensitivity + direction*.01f, .03f, .4f); break;
            case 1: rig.distance = Mathf.Clamp(rig.distance + direction*.5f, 4, 16); break;
            case 2: intensity = Mathf.Clamp01(intensity + step); break;
            case 3: volume = Mathf.Clamp01(volume + step); break;
            case 4: musicVolume = Mathf.Clamp01(musicVolume + step); score.SetVolume(musicVolume); break;
            case 5: rig.fov = Mathf.Clamp(rig.fov + direction, 50, 90); break;
            default: ToggleMenuOption(index,direction); break;
        }
    }

    void UpdateDuelMenu(Keyboard k, Gamepad pad)
    {
        LoadMenu();
        bool home = mode == ScreenMode.Menu;
        bool back = k?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true;
        bool pause = k?.pKey.wasPressedThisFrame == true || pad?.startButton.wasPressedThisFrame == true;
        if (page != 0 && (back || pause)) { MenuPage(0); return; }
        if (!home && (back || pause)) {
            if (mode == ScreenMode.Pause) SetMode(ScreenMode.Playing); else ReturnMenu();
            return;
        }
        if (page == 0 && home) {
            preview ??= new DuelPreview();
            preview.Show(lyra, !reducedMotion, useSceneKael && !lyra ? models[0] : null);
            if (pad?.startButton.wasPressedThisFrame == true) { Begin(false); return; }
            if (k?.digit2Key.wasPressedThisFrame == true || pad?.buttonNorth.wasPressedThisFrame == true) { Begin(true); return; }
            if (k?.mKey.wasPressedThisFrame == true || pad?.rightShoulder.wasPressedThisFrame == true) { ActivateRow(7); return; }
            if (k?.cKey.wasPressedThisFrame == true || pad?.buttonWest.wasPressedThisFrame == true) { ChangeFighter(); return; }
        }
        if (page != 0) {
            if (k?.tabKey.wasPressedThisFrame == true || pad?.rightShoulder.wasPressedThisFrame == true) { MenuPage(page%4+1); return; }
            if (pad?.leftShoulder.wasPressedThisFrame == true) { MenuPage((page+2)%4+1); return; }
        }
        int vertical = k?.downArrowKey.wasPressedThisFrame == true || pad?.dpad.down.wasPressedThisFrame == true ? 1 :
            k?.upArrowKey.wasPressedThisFrame == true || pad?.dpad.up.wasPressedThisFrame == true ? -1 : 0;
        int horizontal = k?.rightArrowKey.wasPressedThisFrame == true || pad?.dpad.right.wasPressedThisFrame == true ? 1 :
            k?.leftArrowKey.wasPressedThisFrame == true || pad?.dpad.left.wasPressedThisFrame == true ? -1 : 0;
        bool accept = k?.enterKey.wasPressedThisFrame == true || k?.numpadEnterKey.wasPressedThisFrame == true ||
            pad?.buttonSouth.wasPressedThisFrame == true;
        if (page == 0) {
            int count = home ? 9 : 7;
            if (vertical != 0) {
                int next = (menuFocus + vertical + count) % count;
                if (mode == ScreenMode.Defeat && next == 1) next += vertical;
                FocusRow(next);
            }
            if (accept) ActivateRow(menuFocus);
            else if (home && horizontal != 0 && menuFocus >= 7) ActivateRow(menuFocus);
        } else if (page == 1) {
            if (vertical != 0) FocusRow(menuFocus/6*6+(menuFocus+vertical+6)%6);
            if (horizontal != 0) FocusRow((menuFocus+6)%12);
            if (accept) SpendPoint(menuFocus);
        } else if (page == 3) {
            if (vertical != 0) FocusRow((menuFocus+vertical+10)%10);
            if (horizontal != 0) AdjustMenuValue(menuFocus,horizontal);
            else if (accept && menuFocus>=6) ToggleMenuOption(menuFocus,1);
        } else if (horizontal != 0) MenuPage((page+horizontal+3)%4+1);
    }

    float Ease(float start, float duration, float delay=0)
    {
        if (reducedMotion) return 1;
        float t = Mathf.Clamp01((Time.unscaledTime-start-delay)/duration);
        return 1-(1-t)*(1-t)*(1-t);
    }

    static void Paint(Texture tex, Rect rect, Color color)
    {
        if (Event.current.type != EventType.Repaint || !tex) return;
        GUI.color = color;
        GUI.DrawTexture(rect,tex);
        GUI.color = Color.white;
    }

    void Glyph(int id, float x, float y, float size, Color color)
    {
        if (Event.current.type != EventType.Repaint) return;
        GUI.color = color;
        GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),glyphs,new Rect(id/16f,0,1/16f,1));
        GUI.color = Color.white;
    }

    void Type(Rect area,string text,int size,Color color,bool display=false,TextAnchor align=TextAnchor.MiddleLeft)
    {
        if (Event.current.type != EventType.Repaint) return;
        var style = display ? headline : caption;
        style.normal.textColor = color;
        style.fontSize = size;
        style.alignment = align;
        GUI.Label(area,text,style);
    }

    bool Press(Rect rect, int row=-1)
    {
        if (rect.Contains(Event.current.mousePosition)) {
            if (row >= 0 && (pointerMoved || Event.current.type == EventType.MouseDown)) FocusRow(row);
        }
        return GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }

    void DrawMenuBackdrop(bool home)
    {
        float marginX = Mathf.Max(0,(Screen.width/GUI.matrix.m00-1280)*.5f);
        float marginY = Mathf.Max(0,(Screen.height/GUI.matrix.m11-720)*.5f);
        Rect bounds = new(-marginX,-marginY,1280+2*marginX,720+2*marginY);
        if (home) {
            if (sector != currentSky) {
                currentSky = sector;
                menuSky = Resources.Load<Texture2D>(sector==0 ? "DuelMenu/Island" : "DuelMenu/Valley");
                skyAt = Time.unscaledTime;
            }
            GUI.DrawTexture(bounds,menuSky,ScaleMode.ScaleAndCrop);
            float flash = 1-Ease(skyAt,.42f);
            if (flash>0) Fill(bounds.x,bounds.y,bounds.width,bounds.height,new Color(1,.83f,.53f,.42f*flash));
        } else Fill(bounds.x,bounds.y,bounds.width,bounds.height,new Color(.01f,.026f,.07f,.66f));
        Paint(shade,new Rect(-marginX,-marginY,710+marginX,bounds.height),new Color(.01f,.035f,.11f,.91f));
        if (page != 0) Fill(bounds.x,bounds.y,bounds.width,bounds.height,new Color(.015f,.03f,.085f,.76f));
        if (reducedMotion || Event.current.type != EventType.Repaint) return;
        float time = Time.unscaledTime;
        for (int i=0;i<32;i++) {
            float t = Mathf.Repeat(time*(.048f+i%6*.009f)+i*.317f,1);
            float x = Mathf.Repeat(109*i+160*t+18*Mathf.Sin(i+time*.6f),1280);
            float y = 730-755*t;
            float radius = 1+i%3;
            Color light = i%3==0 ? Blue : Amber;
            light.a = .75f*Mathf.Sin(t*Mathf.PI);
            Paint(glow,new Rect(x-radius*3,y-radius*3,radius*6,radius*6),light);
            Fill(x-radius*.5f,y-radius*.5f,radius,radius,light);
        }
    }

    bool MenuRow(int index, int icon, float y, string title)
    {
        float enter = Ease(openedAt,.29f,index*.028f);
        float highlight = Ease(focusAt,.15f);
        bool selected = menuFocus == index;
        float amount = selected ? highlight : previousFocus == index ? 1-highlight : 0;
        float x = 48+amount*15-110*(1-enter);
        Rect bounds = new(x,y,408,48);
        bool clicked = Press(bounds,index);
        Paint(ribbon,new Rect(x,y+2,408,44),new Color(.025f,.065f,.15f,.72f*enter));
        if (amount > 0) {
            Color accent = Amber;
            accent.a = amount*enter;
            Paint(streak,new Rect(x-10,y-4,401+30*amount,55),accent);
        }
        Color ink = selected ? Night : White;
        ink.a *= enter;
        Color iconColor = selected ? Night : Amber;
        iconColor.a *= enter;
        if (selected) Glyph(8,x+355+amount*6,y+12,24,ink);
        Glyph(icon,x+24,y+12,24,iconColor);
        Type(new Rect(x+62,y-1,288,48),title,selected?27:24,ink,true);
        return clicked;
    }

    void ShowPlayerCard(bool home)
    {
        float enter = Ease(openedAt,.36f);
        float x = 678+88*(1-enter);
        if (home && preview != null) {
            float slide = 90*(1-Ease(actorAt,.31f));
            Paint(glow,new Rect(x+39,500,360,53),new Color(.01f,.018f,.046f,.87f));
            Paint(preview.Image,new Rect(x-61+slide,3,560,560),Color.white);
        }
        float y = 539+34*(1-enter);
        Paint(ribbon,new Rect(x-38,y,594,103),Night);
        Paint(streak,new Rect(x-37,y-2,380,6),lyra?new Color(1,.21f,.43f):Blue);
        Type(new Rect(x+43,y+3,280,54),lyra?"LYRA VOSS":"KAEL ARDEN",44,White,true);
        Type(new Rect(x+318,y+11,100,38),"NV. "+save.level,26,Amber,true);
        float fraction = save.level==50?1:Mathf.Clamp01(save.xp/save.Next);
        Fill(x+46,y+62,333,5,new Color(.22f,.31f,.47f));
        Fill(x+46,y+62,333*fraction*enter,5,Amber);
        Type(new Rect(x+45,y+70,174,23),save.level==50?"Nível máximo":$"{save.xp:0} / {save.Next} XP",16,White);
        Type(new Rect(x+190,y+70,190,23),save.points+" pts. de atributo",16,Frost,false,TextAnchor.MiddleRight);
        if (!home) return;
        Rect change = new(x-25,y,470,100);
        var tint = menuFocus==8 || change.Contains(Event.current.mousePosition) ? Amber : White;
        Glyph(9,x,y+32,29,tint);
        Glyph(8,x+402,y+32,29,tint);
        if (Press(change,8)) ChangeFighter();
    }

    void DrawRootMenu(bool home)
    {
        bool dead = mode == ScreenMode.Defeat;
        bool won = mode == ScreenMode.Cleared;
        float intro = Ease(openedAt,.36f);
        if (home) {
            Paint(menuLogo,new Rect(34-65*(1-intro),27,447,149),Color.white);
            ShowPlayerCard(true);
            float detail = Ease(focusAt,.2f);
            Paint(ribbon,new Rect(663,10,501,90),Night);
            Type(new Rect(683+18*(1-detail),15,457,32),menuFocus<3?"PRONTO PARA LUTAR":"SEU PRÓXIMO PASSO",19,Amber,true);
            menuDescription ??= new GUIStyle(caption) { wordWrap=true, fontSize=18, alignment=TextAnchor.UpperLeft };
            menuDescription.normal.textColor = new Color(Frost.r,Frost.g,Frost.b,detail);
            GUI.Label(new Rect(683+18*(1-detail),48,455,43),MenuDetails[menuFocus],menuDescription);
        } else {
            Type(new Rect(57,34,605,35),SectorName.ToUpperInvariant(),21,Amber,true);
            Type(new Rect(51,59,700,81),dead?"DERROTA":won?"VITÓRIA":"PAUSA",72,White,true);
            string status = won ? Guardian+" derrotado" : training ? "Treino livre" : "Onda "+wave;
            Type(new Rect(58,141,650,33),status,22,Frost);
            ShowPlayerCard(false);
            Type(new Rect(671,491,514,42),save.level>=6?"Surto Zênite desbloqueado":"Surto Zênite no nível 6",21,Amber,true);
        }
        int action = -1;
        float y = 199;
        if (home) {
            if (MenuRow(0,0,y,"MISSÃO POR ONDAS")) action=0;
            if (MenuRow(1,1,y+52,"MODO HISTÓRIA")) action=1;
            if (MenuRow(2,2,y+104,"TREINO LIVRE")) action=2;
        } else {
            string first = dead?"RECOMEÇAR":won?(sector==0?"IR AO VALE DE ÂMBAR":"NOVO CICLO"):"CONTINUAR";
            if (MenuRow(0,dead?12:14,y,first)) action=0;
            if (!dead && MenuRow(1,12,y+52,"RECOMEÇAR")) action=1;
            if (MenuRow(2,13,y+(dead?52:104),"VOLTAR AO MENU")) action=2;
        }
        y += dead?123:175;
        for (int i=0;i<Tabs.Length;i++)
            if (MenuRow(i+3,i+3,y+49*i,Tabs[i])) action=i+3;
        if (home) {
            Rect map = new(55,590,400,51);
            bool over = menuFocus==7 || map.Contains(Event.current.mousePosition);
            Paint(ribbon,map,over?Amber:Night);
            Glyph(7,74,604,23,over?Night:Amber);
            Type(new Rect(112,591,255,48),SectorName.ToUpperInvariant(),23,over?Night:White,true);
            Glyph(8,331,605,20,over?Night:White);
            if (Press(map,7)) action=7;
        }
        Footer(home?"M   Mudar mapa          C   Trocar lutador":"Esc   Voltar");
        if (action>=0) ActivateRow(action);
    }

    void Footer(string hint)
    {
        Fill(0,665,1280,55,Night);
        Fill(0,665,1280,1,new Color(.32f,.63f,1,.42f));
        Type(new Rect(55,665,570,55),"Setas   Navegar            Enter   Confirmar",18,Frost);
        Type(new Rect(610,665,615,55),hint,18,White,false,TextAnchor.MiddleRight);
    }

    bool ActionButton(Rect rect,string title,bool primary=false)
    {
        bool over = rect.Contains(Event.current.mousePosition);
        Paint(primary?streak:ribbon,rect,over?White:primary?Amber:new Color(.15f,.28f,.46f));
        Type(rect,title,20,over||primary?Night:White,true,TextAnchor.MiddleCenter);
        return Press(rect);
    }

    void DrawSubMenu()
    {
        int next = page;
        Paint(menuLogo,new Rect(54,24,265,88),White);
        Type(new Rect(420,31,798,60),(lyra?"LYRA VOSS":"KAEL ARDEN")+"    /    NV. "+save.level,27,White,true,TextAnchor.MiddleRight);
        for (int i=0;i<4;i++) {
            Rect tab = new(61+i*291,120,289,49);
            bool active = i+1==page;
            bool hover = tab.Contains(Event.current.mousePosition);
            Color c = active ? Night : hover ? Amber : White;
            Paint(active?streak:ribbon,tab,active?Amber:Night);
            Glyph(i+3,tab.x+21,132,24,c);
            Type(new Rect(tab.x+57,120,230,48),Tabs[i],23,c,true);
            if (Press(tab)) next=i+1;
        }
        float top = 185+30*(1-Ease(openedAt,.26f));
        GUI.BeginGroup(new Rect(63,top,1152,422));
        Fill(0,0,1152,422,new Color(.018f,.043f,.1f,.92f));
        switch (page) {
            case 1: DrawEvolution(); break;
            case 2: DrawMissions(); break;
            case 3: DrawOptions(); break;
            case 4: DrawCommands(); break;
        }
        GUI.EndGroup();
        if (ActionButton(new Rect(63,612,184,44),"VOLTAR")) next=0;
        Footer("Tab   Próxima aba           Esc   Voltar");
        if (next!=page) MenuPage(next);
    }

    void DrawEvolution()
    {
        for (int column=0;column<2;column++) {
            float x=26+column*574;
            bool skill=column==1;
            int points=skill?save.skillPoints:save.points;
            Type(new Rect(x,9,302,47),skill?"HABILIDADES":"ATRIBUTOS",25,Amber,true);
            Type(new Rect(x+314,9,183,47),points+" pontos",20,Frost,false,TextAnchor.MiddleRight);
            for (int i=0;i<6;i++) {
                int index=column*6+i;
                float y=61+i*58;
                int value=skill?save.skills[i]:save.attrs[i];
                bool available=points>0 && (!skill || value<Moves.Caps[i]);
                Rect row=new(x,y,521,51);
                bool active=menuFocus==index;
                Fill(x,y,521,51,active?new Color(.12f,.26f,.45f):new Color(.05f,.1f,.19f));
                if (active) Fill(x,y,4,51,Amber);
                Type(new Rect(x+20,y,315,51),skill?Moves.Skills[i]:Moves.Attr[i],21,White);
                Type(new Rect(x+320,y,118,51),skill?value+" / "+Moves.Caps[i]:value.ToString(),23,White,true,TextAnchor.MiddleRight);
                Glyph(10,x+466,y+12,27,available?Amber:Pale);
                if (Press(row,index) && available) SpendPoint(index);
            }
        }
    }

    void DrawMissions()
    {
        for (int i=0;i<8;i++) {
            float y=12+50*i;
            float goal=Moves.Goals[i], progress=Mathf.Min(goal,save.progress[i]);
            if (i%2==0) Fill(17,y,1118,49,new Color(.052f,.11f,.2f));
            Glyph(save.done[i]?11:4,36,y+13,23,save.done[i]?Blue:Amber);
            Type(new Rect(75,y,294,49),Moves.MissionNames[i],22,White,true);
            Type(new Rect(377,y,214,49),Goals[i],18,Frost);
            Fill(592,y+22,201,5,new Color(.18f,.28f,.43f));
            Fill(592,y+22,201*progress/goal*Ease(openedAt,.4f,.035f*i),5,Blue);
            Type(new Rect(800,y,130,49),$"{progress:0} / {goal:0}",18,White,false,TextAnchor.MiddleRight);
            Type(new Rect(946,y,158,49),save.done[i]?"Concluída":"+"+Moves.Rewards[i]+" XP",19,save.done[i]?Blue:Amber,true,TextAnchor.MiddleRight);
        }
    }

    float OptionSlider(int index,string title,float value,float low,float high)
    {
        float y=18+65*index;
        bool active=menuFocus==index;
        Rect bounds=new(29,y,564,54);
        if (bounds.Contains(Event.current.mousePosition) && (pointerMoved || Event.current.type==EventType.MouseDown)) FocusRow(index);
        Type(new Rect(35,y,318,32),title,21,active?Amber:White);
        string number = high==1 ? Mathf.RoundToInt(value*100)+"%" : value.ToString("0.##");
        Type(new Rect(424,y,160,32),number,20,White,true,TextAnchor.MiddleRight);
        float pos=544*Mathf.InverseLerp(low,high,value);
        Fill(36,y+41,544,5,new Color(.17f,.27f,.4f));
        Fill(36,y+41,pos,5,active?Amber:Blue);
        Fill(32+pos,y+35,9,17,White);
        return GUI.HorizontalSlider(new Rect(32,y+33,553,23),value,low,high,GUIStyle.none,sliderThumb);
    }

    GUIStyle sliderThumb;
    void DrawOptions()
    {
        sliderThumb ??= new GUIStyle { fixedWidth=9, fixedHeight=22 };
        LoadDuelHud();
        rig.sensitivity=OptionSlider(0,"Sensibilidade",rig.sensitivity,.03f,.4f);
        rig.distance=OptionSlider(1,"Distância da câmera",rig.distance,4,16);
        intensity=OptionSlider(2,"Tremor de impacto",intensity,0,1);
        volume=OptionSlider(3,"Volume dos efeitos",volume,0,1);
        float music=OptionSlider(4,"Volume da música",musicVolume,0,1);
        if (musicVolume!=music) { musicVolume=music; score.SetVolume(music); }
        rig.fov=OptionSlider(5,"Campo de visão",rig.fov,50,90);
        OptionSwitch(6,"Campo de visão dinâmico",rig.dynamicFov?"Ligado":"Desligado");
        OptionSwitch(7,"Inverter eixo Y",rig.invert?"Sim":"Não");
        OptionSwitch(8,"Estilo da HUD",DuelNames[duelStyle]);
        OptionSwitch(9,"Reduzir movimento do menu",reducedMotion?"Sim":"Não");
    }

    void OptionSwitch(int index,string title,string state)
    {
        Rect box=new(628,25+95*(index-6),498,82);
        bool active=menuFocus==index;
        Paint(ribbon,box,active?new Color(.18f,.33f,.52f):new Color(.07f,.16f,.3f));
        Type(new Rect(652,box.y+7,435,32),title,20,Frost);
        Type(new Rect(652,box.y+35,420,35),state,24,active?Amber:White,true);
        Glyph(8,1068,box.y+28,23,active?Amber:White);
        if (Press(box,index)) ToggleMenuOption(index,1);
    }

    void DrawCommands()
    {
        commandDescription ??= new GUIStyle(caption) { wordWrap=true, fontSize=17, alignment=TextAnchor.MiddleLeft };
        commandDescription.normal.textColor = White;
        for (int i=0;i<Commands.Length;i++) {
            float x=17+i/8*566, y=12+i%8*50;
            if (i%2==0) Fill(x,y,550,49,new Color(.052f,.11f,.2f));
            Type(new Rect(x+15,y,154,49),Commands[i],19,Amber,true);
            GUI.Label(new Rect(x+173,y,364,49),CommandText[i],commandDescription);
        }
    }

    void DrawDuelMenu()
    {
        LoadMenu();
        Vector2 pointer=Event.current.mousePosition;
        pointerMoved=(pointer-lastPointer).sqrMagnitude>1;
        if (pointerMoved) lastPointer=pointer;
        bool home=mode==ScreenMode.Menu;
        DrawMenuBackdrop(home);
        if (page==0) DrawRootMenu(home); else DrawSubMenu();
    }
}

