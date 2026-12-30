using UnityEngine;
using UnityEngine.InputSystem;

#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
[RequireComponent(typeof(CharacterController))]
public partial class Fighter : MonoBehaviour
{
    public Transform visual,cam;
    public readonly Combatant[] team=new Combatant[4];
    public Progression save;
    public bool locked;
    enum ScreenMode { Menu, Playing, Pause, Defeat, Cleared, Story }
    ScreenMode mode;
    bool training,lyra;
    int wave,page;
    float nextWave,stop,slow,messageTime,autosave;
    string message;
    readonly float[] think=new float[4],defend=new float[4];
    readonly CharacterController[] bodies=new CharacterController[4];
    readonly Transform[] models=new Transform[4];
    FollowCamera rig;
    Camera gameCamera;
    ArenaMusic score;

    float musicVolume;
    MeshCollider ground;
    public Collider ArenaSurface=>ground;
    Combatant Hero=>team[0];
    string Key=>lyra?"GFZ.Lyra.1":"GFZ.Kael.1";
    static readonly string[] roles={"Brutamontes","Duelista","Atirador","Chefe","Treino"};
    #if UNITY_EDITOR
    // Domain reload drops runtime-only combatants and effects.
    void OnEnable()
    {
        if(!Application.isPlaying||!rig||save==null||score!=null)return;
        var scene=gameObject.scene;
        if(!scene.isLoaded||scene.buildIndex<0||UnityEngine.SceneManagement.SceneManager.sceneCount!=1)return;
        Debug.LogWarning("Scripts recompilados. Reiniciando a cena para reconstruir o combate.");
        enabled=false;
        UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(scene.buildIndex);
    }
    #endif
    void Start()
    {
        rig=cam?cam.GetComponent<FollowCamera>():null;
        gameCamera=cam?cam.GetComponent<Camera>():null;
        var arena=FindAnyObjectByType<ArenaOne>();
        if(arena){
            ground=arena.GetComponent<MeshCollider>();
            if(!ground||!ground.sharedMesh||!arena.GetComponent<MeshFilter>().sharedMesh){
                Debug.LogError("Arena sem malha ou colisão. Confira a importação de Arena1Original/model.fbx.");
                enabled=false;return;
            }
        }
        var partner=FindAnyObjectByType<Target>();
        if(!partner||!rig||!gameCamera||!visual||visual.childCount==0||partner.transform.childCount==0){
            Debug.LogError("Cena incompleta: verifique câmera, lutadores e modelos.");enabled=false;return;
        }
        bodies[0]=GetComponent<CharacterController>();bodies[1]=partner.GetComponent<CharacterController>();
        models[0]=visual.GetChild(0);models[1]=partner.transform.GetChild(0);
        for(int i=2;i<4;i++){
            bodies[i]=Instantiate(bodies[1]);models[i]=bodies[i].transform.GetChild(0);
        }
        InstallHeroes();
        for(int i=1;i<4;i++)bodies[i].gameObject.SetActive(false);
        rig.sensitivity=PlayerPrefs.GetFloat("GFZ.sens",.12f);
        rig.distance=PlayerPrefs.GetFloat("GFZ.zoom",9);
        intensity=PlayerPrefs.GetFloat("GFZ.shake",1);
        volume=PlayerPrefs.GetFloat("GFZ.volume",.5f);
        rig.fov=PlayerPrefs.GetFloat("GFZ.fov",62);
        rig.invert=PlayerPrefs.GetInt("GFZ.invert",0)!=0;
        rig.dynamicFov=PlayerPrefs.GetInt("GFZ.dynamic",1)!=0;
        Load();InitFx();
        musicVolume=PlayerPrefs.GetFloat("GFZ.music",.5f);
        score=new ArenaMusic(gameObject,musicVolume);
        SetMode(ScreenMode.Menu);
    }
    void Load()
    {
        save=null;
        if(PlayerPrefs.HasKey(Key)){
            string raw=PlayerPrefs.GetString(Key);
            try{save=JsonUtility.FromJson<Progression>(raw);}
            catch(System.ArgumentException ex){Debug.LogWarning(ex.Message);}
            if(save==null||!save.IsValid()){
                string backup=Key+".invalid."+System.Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(backup,raw);
                PlayerPrefs.Save();
                Debug.LogWarning("Perfil inválido preservado em "+backup+". Iniciando novo perfil.");
                save=null;
            }
        }
        save??=Progression.New(lyra);
    }
    void Save()
    {
        if(save==null||!rig)return;
        PlayerPrefs.SetString(Key,JsonUtility.ToJson(save));
        PlayerPrefs.SetFloat("GFZ.sens",rig.sensitivity);PlayerPrefs.SetFloat("GFZ.zoom",rig.distance);
        PlayerPrefs.SetFloat("GFZ.shake",intensity);PlayerPrefs.SetFloat("GFZ.volume",volume);
        PlayerPrefs.SetFloat("GFZ.fov",rig.fov);
        PlayerPrefs.SetInt("GFZ.invert",rig.invert?1:0);
        PlayerPrefs.SetInt("GFZ.dynamic",rig.dynamicFov?1:0);
        PlayerPrefs.SetFloat("GFZ.music",musicVolume);
        PlayerPrefs.Save();
    }
    void OnDisable(){preview?.Dispose();preview=null;Save();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    void OnApplicationFocus(bool active){if(!active&&isActiveAndEnabled&&score!=null&&mode==ScreenMode.Playing)SetMode(ScreenMode.Pause);}
    void SetMode(ScreenMode next)
    {
        mode=next;MenuPage(0);bool play=mode==ScreenMode.Playing;
        rig.active=play;Cursor.lockState=play?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!play;
        if(next==ScreenMode.Menu||next==ScreenMode.Defeat||next==ScreenMode.Cleared)score.Stop();
        else score.Pause(!play);
        if(!play)Save();
    }
    void Choose()
    {
        Save();lyra=!lyra;
        models[0].SetParent(bodies[1].transform,false);models[1].SetParent(visual,false);
        (models[0],models[1])=(models[1],models[0]);
        for(int i=2;i<4;i++){
            Destroy(models[i].gameObject);models[i]=Instantiate(models[1],bodies[i].transform,false);
        }
        Load();
    }
    void Clear(int i)
    {
        if(i==1&&guardianBody){
            guardianBody.SetActive(false);Destroy(guardianBody);guardianBody=null;
            models[1].gameObject.SetActive(true);
        }
        if(team[i]!=null)team[i].pose.Reset();
        ClearScrel(i);
        team[i]=null;
        if(i>0)bodies[i].gameObject.SetActive(false);
    }
    void ReturnMenu()
    {
        story=false;
        for(int i=0;i<4;i++)Clear(i);
        ResetFx();rig.ResetView();Place(bodies[0],Vector3.zero,false);
        transform.rotation=Quaternion.identity;SetMode(ScreenMode.Menu);
    }
    void Begin(bool practice)
    {
        ReturnMenu();training=practice;wave=sector*4;locked=false;stop=slow=autosave=0;
        team[0]=new Combatant(this,bodies[0],models[0],-1,save.Player);
        Spawn();SetMode(ScreenMode.Playing);
    }
    void Spawn()
    {
        if(!training)wave++;
        nextWave=-1;ResetFx();
        int count=training?1:Stats.Count(wave);
        score.StartWave(!training && Stats.Role(wave,0)==3);
        for(int i=1;i<4;i++){
            Clear(i);if(i>count)continue;
            int role=training?4:Stats.Role(wave,i-1);
            float tier=training?1+save.level*.12f:Stats.Tier(wave);
            var cc=bodies[i];cc.gameObject.SetActive(true);
            var enemyModel=EnemyVisual(i,role);
            Vector3 spawn=Hero.Pos+Quaternion.Euler(0,55*(i-1),0)*transform.forward*(training?5:10);
            if(Combatant.Flat(spawn).magnitude>55)spawn=Hero.Pos-transform.forward*9+transform.right*(i-1)*3;
            Place(cc,spawn,false);cc.transform.rotation=Quaternion.LookRotation(Combatant.Flat(Hero.Pos-cc.transform.position).normalized);
            team[i]=new Combatant(this,cc,enemyModel,role,Stats.Enemy(role,tier)){target=Hero};
            think[i]=.6f+i*.2f;defend[i]=0;
        }
        if(!training&&team[1].role==3)ShowGuardian();
        Hero.target=team[1];Notice(training?"Treino livre":wave%4==0?$"Duelo final   •   {Guardian}":$"Onda {wave}");
    }
    public void Place(CharacterController cc,Vector3 destination,bool airborne)
    {
        Vector3 xz=Vector3.ClampMagnitude(Combatant.Flat(destination),ArenaSea.Radius-1);
        float sole=cc.height*.5f-cc.center.y;
        float floor=sole;
        if(ground){
            if(!ground.Raycast(new Ray(xz+Vector3.up*115,Vector3.down),out var hit,170)||hit.normal.y<.55f){
                xz=Vector3.zero;
                ground.Raycast(new Ray(Vector3.up*115,Vector3.down),out hit,170);
            }
            floor=hit.point.y+sole+.005f;
        }
        cc.enabled=false;cc.transform.position=xz+Vector3.up*(airborne?Mathf.Max(destination.y,floor):floor);cc.enabled=true;
        if(!airborne)cc.Move(Vector3.down*.025f);
    }
    public bool Wall(Vector3 a,Vector3 b)=>ground&&ground.Raycast(new Ray(a,b-a),out _,Vector3.Distance(a,b));
    void SelectTarget(bool cycle)
    {
        if(!cycle&&locked&&Hero.target!=null&&Hero.target.Alive)return;
        int index=System.Array.IndexOf(team,Hero.target);
        float best=float.MaxValue;Hero.target=null;
        for(int j=1;j<=3;j++){
            int i=cycle?1+(Mathf.Max(0,index)+j-1)%3:j;
            var e=team[i];if(e==null||!e.Alive)continue;
            float d=(e.Pos-Hero.Pos).sqrMagnitude;
            if(d<best){best=d;Hero.target=e;if(cycle)break;}
        }
    }
    Intent Controls(Keyboard k,Mouse m)
    {
        var pad=Gamepad.current;
        if(k?.tabKey.wasPressedThisFrame==true||m?.middleButton.wasPressedThisFrame==true||pad?.rightStickButton.wasPressedThisFrame==true)locked=!locked;
        if(k?.vKey.wasPressedThisFrame==true||pad?.selectButton.wasPressedThisFrame==true){locked=true;SelectTarget(true);}else SelectTarget(false);
        rig.focusEnemy=locked?Hero.target?.root:null;
        Vector3 forward=locked&&Hero.target!=null?Combatant.Flat(Hero.Aim):Vector3.zero;
        if(forward.sqrMagnitude<.0001f)forward=Combatant.Flat(cam.forward);
        forward.Normalize();
        Vector2 axis=k==null?Vector2.zero:new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(),k.wKey.ReadValue()-k.sKey.ReadValue());
        if(pad!=null)axis+=pad.leftStick.ReadValue();
        Vector3 d=forward*axis.y+Vector3.Cross(Vector3.up,forward)*axis.x;
        return new Intent{
            move=Vector3.ClampMagnitude(d,1),run=k?.leftShiftKey.isPressed==true||pad?.leftStickButton.isPressed==true,
            jump=k?.spaceKey.wasPressedThisFrame==true||pad?.buttonSouth.wasPressedThisFrame==true,
            fly=k?.fKey.wasPressedThisFrame==true||pad?.dpad.right.wasPressedThisFrame==true,
            vertical=Mathf.Max(k?.spaceKey.ReadValue()??0,pad?.buttonSouth.ReadValue()??0)-
                Mathf.Max(k?.cKey.ReadValue()??0,Mathf.Max(k?.leftCtrlKey.ReadValue()??0,pad?.dpad.down.ReadValue()??0)),
            hold=k?.gKey.isPressed==true||pad?.rightTrigger.isPressed==true,
            guard=k?.xKey.isPressed==true||pad?.leftShoulder.isPressed==true,
            charge=k?.zKey.isPressed==true||pad?.leftTrigger.isPressed==true,
            action=k?.tKey.wasPressedThisFrame==true||pad?.dpad.up.wasPressedThisFrame==true?Command.Transform:k?.eKey.wasPressedThisFrame==true||pad?.dpad.left.wasPressedThisFrame==true?Command.Teleport:
                k?.qKey.wasPressedThisFrame==true||pad?.buttonEast.wasPressedThisFrame==true?Command.Dash:k?.gKey.wasPressedThisFrame==true||pad?.rightTrigger.wasPressedThisFrame==true?Command.Special:
                k?.rKey.wasPressedThisFrame==true||pad?.rightShoulder.wasPressedThisFrame==true?Command.Blast:m?.rightButton.wasPressedThisFrame==true||pad?.buttonNorth.wasPressedThisFrame==true?Command.Heavy:
                m?.leftButton.wasPressedThisFrame==true||pad?.buttonWest.wasPressedThisFrame==true?Command.Light:Command.None
        };
    }
    Intent Brain(int index,float dt)
    {
        var e=team[index];if(e.role==4)return default;
        Vector3 delta=Hero.Pos-e.Pos;float range=delta.magnitude;
        bool boss=e.role==3,sniper=e.role==2||(boss&&sector==1);
        Vector3 toward=Combatant.Flat(delta).normalized;
        var input=new Intent{hold=true,run=range>15,vertical=Mathf.Clamp(delta.y,-1,1),
            move=range>(sniper?16:2.2f)?toward:sniper&&range<9?-toward:Vector3.zero,
            fly=e.flying?(!Hero.flying&&Mathf.Abs(delta.y)<1):Hero.flying||delta.y>3};
        defend[index]-=dt;think[index]-=dt;
        if(think[index]<=0&&e.stun<=0){
            think[index]=Random.Range(.23f,.46f)*(boss?.78f:1);
            float roll=Random.value;
            if(boss&&e.form==0&&e.hp<e.stats.hp*.5f&&e.energy>=20)input.action=Command.Transform;
            else if(e.counter>0)input.action=Command.Light;
            else if(range<5&&Hero.strike!=Strike.None&&roll<.23f)defend[index]=.43f;
            else if(range<4)input.action=roll<(boss&&sector==0?.6f:e.role==0?.37f:.15f)?Command.Heavy:Command.Light;
            else if((range>26||Wall(e.Pos,Hero.Pos))&&e.tpCD<=0)input.action=Command.Teleport;
            else if((boss||sniper)&&e.energy>45&&e.specialCD<=0&&roll<.45f)input.action=Command.Special;
            else if(sniper||roll<.3f)input.action=Command.Blast;
            else if(range>10)input.action=Command.Dash;
        }
        input.guard=defend[index]>0;input.charge=range>9&&e.energy<12;
        return input;
    }
    void Update()
    {
        var k=Keyboard.current;var m=Mouse.current;
        var pad=Gamepad.current;
        if(mode==ScreenMode.Story){
            if(k?.escapeKey.wasPressedThisFrame==true||pad?.buttonEast.wasPressedThisFrame==true){ReturnMenu();return;}
            if(k?.enterKey.wasPressedThisFrame==true||pad?.buttonSouth.wasPressedThisFrame==true)AdvanceStory();
            return;
        }
        if(mode!=ScreenMode.Playing){
            if(mode==ScreenMode.Defeat||mode==ScreenMode.Cleared)
                foreach(var actor in team)actor?.FinishKnockout(Time.unscaledDeltaTime);
            UpdateDuelMenu(k,pad);
            return;
        }
        if(k?.escapeKey.wasPressedThisFrame==true||k?.pKey.wasPressedThisFrame==true||pad?.startButton.wasPressedThisFrame==true){
            SetMode(ScreenMode.Pause);
            return;
        }
        if(team[1]!=null && team[1].role==3 && team[1].Alive) score.BossHealth((float)team[1].hp/team[1].stats.hp);
        score.Tick(Time.unscaledDeltaTime);
        var input=Controls(k,m);
        rig.boost=input.run&&input.move.sqrMagnitude>.1f?(Hero.flying?12:5):0;if(rival!=null&&input.action==Command.Special){pressure+=.045f;input.action=Command.None;}
        Hero.Queue(input);
        float dt=Mathf.Min(.07f,Time.unscaledDeltaTime);
        if((stop-=dt)>0)return;
        if((slow-=dt)>0)dt*=.4f;
        messageTime-=dt;autosave+=dt;
        if(autosave>12){Save();autosave=0;}
        int steps=Mathf.CeilToInt(dt*90);
        for(int step=0;step<steps;step++){
            float h=dt/steps;
            Hero.Tick(input,h);input.fly=false;
            for(int j=1;j<4;j++){
                var e=team[j];if(e==null||!e.Alive)continue;
                var ai=Brain(j,h);e.Queue(ai);e.Tick(ai,h);
            }
            SimulateShots(h);
            if(stop>0||!Hero.Alive)break;
        }
        int oldLevel=save.level;
        int mission=save.Check();
        if(mission>=0)Notice(Moves.MissionNames[mission]+"   +"+Moves.Rewards[mission]+" XP");
        if(save.level!=oldLevel)Hero.Refresh();
        foreach(var actor in team)actor?.Animate(dt);
        PoseGuardian();
        UpdateFx(dt);
        if(!Hero.Alive){SetMode(ScreenMode.Defeat);return;}
        if(nextWave>=0){
            if((nextWave-=dt)<=0)Spawn();
        }else{
            bool alive=false;
            for(int i=1;i<4;i++)if(team[i]!=null&&team[i].Alive)alive=true;
            if(!alive){
                if(story){FinishStoryFight();return;}
                nextWave=training?.5f:4;
                if(!training){
                    save.progress[6]=Mathf.Max(save.progress[6],wave);
                    Hero.hp=Mathf.Min(Hero.stats.hp,Hero.hp+Hero.stats.hp*.35f);
                    Hero.energy=Mathf.Min(Hero.stats.energy,Hero.energy+Hero.stats.energy*.35f);
                    if(wave%4==0){SetMode(ScreenMode.Cleared);return;}
                    Notice($"Onda {wave} concluída");Save();
                }
            }
        }
    }
    public void Notice(string msg){message=msg;messageTime=2.2f;}
    public void Freeze(float duration){stop=Mathf.Max(stop,duration);}
    public void Impact(Combatant a,Combatant v,float damage,bool guarded,float duration,Strike id)
    {
        Pulse(v.Pos,guarded?Color.cyan:a.Tint,guarded?1.1f:2);
        Freeze(duration);rig.shake=intensity*(guarded?.03f:.1f);
        ShowDamage(v.Pos,damage);Sfx(guarded?Cue.Guard:id==Strike.special?Cue.Burst:id==Strike.blast?Cue.Blast:id==Strike.heavy?Cue.Heavy:Cue.Punch);
        if(!v.Alive){v.cc.enabled=false;if(rig.focusEnemy==v.root)rig.focusEnemy=null;}
        if(!a.Player)return;
        int level=save.level;
        save.progress[2]=Mathf.Max(save.progress[2],a.combo);
        if(!guarded&&a.combo>0&&a.combo%4==0)slow=.18f;
        if(training){save.progress[7]+=damage;save.Gain(damage*.02f);}
        if(!v.Alive&&!training){
            save.progress[0]++;save.progress[1]++;
            if(a.form!=0)save.progress[5]++;
            save.Gain(Mathf.Round(40*Stats.Tier(wave)*(v.role==3?5:1)));
        }
        if(level!=save.level){a.Refresh();a.hp=Mathf.Min(a.stats.hp,a.hp+a.stats.hp*.3f);Pulse(a.Pos,Gold,3);Notice("Nível "+save.level);}
    }
}
