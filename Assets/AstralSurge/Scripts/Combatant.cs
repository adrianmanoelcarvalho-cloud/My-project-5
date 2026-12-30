using UnityEngine;

public struct Intent
{
    public Vector3 move;
    public float vertical;
    public bool run,jump,fly,guard,charge,hold;
    public Command action;
}

// Shared simulation for keyboard, enemies and the training partner.
public sealed class Combatant
{
    public readonly CharacterController cc;
    public readonly Transform root;
    public readonly int role;
    public readonly FightPose pose;
    public readonly bool isKael;
    public readonly Fighter game;
    public Combatant target;
    public bool Player=>role==-1;
    public Vector3 Pos=>root.position;
    public bool Alive=>hp>0;
    public int form,combo;
    public float hp,energy,invincible,stun,guardTime,counter,elapsed,blastCD,specialCD,dashCD,tpCD;
    public bool blocking,charging,flying,holding;
    public Strike strike=Strike.None;
    public Stats stats=>basis.Form(form);
    public Color Tint=>form switch {1=>new Color(1,.79f,.2f),2=>new Color(1,.29f,.47f),3=>new Color(.69f,.29f,1),
        _=>Player?new Color(.2f,.85f,1):new Color(1,.26f,.14f)};
    // Metragem que os ciclos de passo do banco sustentam sem deslizar.
    // Medidas em Tools/anim/measure_stride.py: walk 1,2 m e run 2,1 m por ciclo.
    public const float WalkSpeed=2.1f, RunSpeed=5.2f;
    Stats basis;
    Command buffer;
    float lifetime,jumpBuffer,chain,comboTime,stunAge,hurtWindow,transformCD,phase,dash,warp,beamTick,land,walkTime;
    int pending,hurtCount,gauge;
    bool warped;
    float groundSpeed,airTime,knockoutTime;
    bool backing;
    Strike previous=Strike.None;
    int hitMask;
    Vector3 velocity,dir,destination;
    public bool Beaming=>strike==Strike.special && elapsed>=Moves.Get(strike).Windup && elapsed<Moves.Get(strike).Windup+Moves.Get(strike).Active;
    public Vector3 Aim=>target!=null && target.Alive?(target.Pos-Pos).normalized:root.forward;
    public static Vector3 Flat(Vector3 v)=>new(v.x,0,v.z);
    int Rank(int i)=>Player?game.save.skills[i]:0;
    float Cost(float c)=>c*(1-.06f*Rank(2));
    bool Pay(float c){if(energy<Cost(c))return false;energy-=Cost(c);return true;}
    public Combatant(Fighter host,CharacterController controller,Transform model,int kind,Stats initial)
    {
        game=host;cc=controller;root=cc.transform;role=kind;basis=initial;
        isKael=model.TryGetComponent<SkinnedMeshRenderer>(out var skin) && skin.sharedMesh &&
            (skin.sharedMesh.name=="AzulBody" || skin.sharedMesh.name=="Azul");
        pose=new FightPose(model);hp=stats.hp;energy=stats.energy;
    }
    public void Refresh(){
        float old=stats.hp,oldE=stats.energy;basis=game.save.Player;
        hp*=stats.hp/old;energy*=stats.energy/oldE;
    }
    public void Queue(Intent i)
    {
        if(i.action!=Command.None){buffer=i.action;lifetime=.28f;}
        if(i.jump)jumpBuffer=.3f;
        holding=i.hold;
    }
    void Face(Vector3 wish)
    {
        var h=Flat(wish);
        if(h.sqrMagnitude>.001f)root.rotation=Quaternion.LookRotation(h);
    }
    void Free()
    {
        strike=Strike.None;blocking=charging=false;dash=warp=0;
        // O impulso do golpe morre com ele; senao vira derrapagem depois da animacao.
        velocity=Vector3.up*velocity.y;
    }
    public void Stagger(float duration,Vector3 knock)
    {
        Free();chain=0;stun=duration;stunAge=0;velocity=knock;buffer=Command.None;
    }
    public void Tick(Intent input,float dt)
    {
        if(!Alive)return;
        dashCD-=dt;tpCD-=dt;blastCD-=dt;specialCD-=dt;transformCD-=dt;
        invincible-=dt;counter=Mathf.Max(0,counter-dt);chain-=dt;
        if((comboTime-=dt)<=0)combo=0;
        if((hurtWindow-=dt)<=0)hurtCount=0;
        if((lifetime-=dt)<=0)buffer=Command.None;
        jumpBuffer-=dt;land-=dt;
        if(form!=0&&phase<=0){
            energy-=Cost(Moves.Form[form,5])*dt;
            if(energy<=0){form=0;energy=0;}
        }
        if(role==4&&hp<stats.hp*.4f)hp+=stats.hp*.05f*dt;
        if(stun>0){
            stunAge+=dt;stun-=dt;velocity*=Mathf.Exp(-5*dt);
            if(stunAge>.2f&&buffer==Command.Dash&&stun<1.3f&&Pay(8)){
                stun=0;invincible=.35f;buffer=Command.None;velocity=-root.forward*22;
            }
        }else if(phase>0){
            phase-=dt;
            if(phase<=.5f&&pending!=form){form=pending;game.Sfx(Fighter.Cue.Transform);game.Pulse(Pos,Tint,5);}
            velocity=Vector3.zero;
        }else if(warp>0){
            warp-=dt;
            if(!warped&&warp<=.19f){
                game.Sfx(Fighter.Cue.Warp);warped=true;game.Place(cc,destination,flying);Face(Aim);game.Pulse(Pos,Tint,2);
            }
        }else if(dash>0){
            dash-=dt;float t=1-Mathf.Clamp01(dash/.22f);
            velocity=dir*(64*Mathf.Max(.9f,stats.speed)*(1-t*t)+10);
        }else if(strike!=Strike.None)Attack(input,dt);
        else {
            if(input.fly){flying=!flying;velocity.y=flying?4:0;jumpBuffer=0;}
            if(blocking){
                guardTime+=dt;
                if((!input.guard&&guardTime>.12f)||energy<.5f||buffer==Command.Light||buffer==Command.Heavy)blocking=false;
            }
            charging=false;
            if(!Act(input)){
                if(input.guard&&energy>1&&!blocking){blocking=true;guardTime=0;}
                charging=input.charge&&!blocking;
                if(charging)energy+=38*(1+.03f*Rank(2))*dt;
                if(blocking||charging){
                    velocity=Vector3.Lerp(velocity,Vector3.zero,dt*14);Face(Aim);
                    if(blocking)energy+=stats.regen*.4f*dt;
                }else Travel(input,dt);
            }
        }
        if(!flying&&dash<=0&&warp<=0&&phase<=0){
            if(cc.isGrounded&&velocity.y<0)velocity.y=-2;
            velocity.y-=40*dt;
        }
        energy=Mathf.Clamp(energy,0,stats.energy);
        var before=Pos;
        var motion=velocity*dt;
        if(cc.isGrounded&&!flying&&velocity.y<=0&&warp<=0&&phase<=0)
            motion.y=Mathf.Min(motion.y,-.035f);
        var flags=cc.Move(motion);
        if((flags&CollisionFlags.Above)!=0&&velocity.y>0)velocity.y=0;
        if((flags&CollisionFlags.Below)!=0){
            if(!flying&&airTime>.065f)land=.14f;
            airTime=0;
            if(velocity.y<0)velocity.y=0;
        }else if(!flying)airTime+=dt;
        else airTime=0;
        var actual=Flat(Pos-before);
        backing=Vector3.Dot(actual,root.forward)<-actual.magnitude*.3f;
        groundSpeed=actual.magnitude/Mathf.Max(dt,.00001f);
        if((flags&CollisionFlags.Sides)!=0&&groundSpeed<.25f){
            velocity.x=0;velocity.z=0;
        }
        if(Player&&flying)game.save.progress[3]+=Vector3.Distance(before,Pos);
        if(Pos.y < -6 || Flat(Pos).sqrMagnitude>68*68 || Pos.y>84){
            var dest=Pos.y < -6 ? Vector3.zero : Vector3.ClampMagnitude(Flat(Pos),65)+Vector3.up*Mathf.Min(82,Pos.y);
            game.Place(cc,dest,flying);velocity=Vector3.zero;
        }
        walkTime+=dt;
    }
    void Travel(Intent i,float dt)
    {
        if(jumpBuffer>0){
            if(cc.isGrounded&&!flying){velocity.y=16;jumpBuffer=0;}
            else if(!flying){flying=true;jumpBuffer=0;}
        }
        bool boost=i.run&&energy>4&&i.move.sqrMagnitude>.01f;
        float rate=flying?(boost?66:30)*(1+.06f*Rank(3)):(i.run?RunSpeed:WalkSpeed);
        var wish=i.move*rate*stats.speed;
        if(flying)wish.y=i.vertical*22*stats.speed*(1+.06f*Rank(3));
        else wish.y=velocity.y;
        // No chao o freio e mais curto que a aceleracao para o personagem parar no seco.
        float grip=flying?4.2f:cc.isGrounded?(i.move.sqrMagnitude<.02f?22f:11f):4f;
        velocity=Vector3.Lerp(velocity,wish,1-Mathf.Exp(-grip*dt));
        if(flying&&boost)energy-=Cost(5)*dt;
        else energy+=stats.regen*(flying?.8f:1)*dt;
        Face((!Player||game.locked)&&target!=null?Aim:i.move);
    }
    bool Act(Intent i)
    {
        if(buffer==Command.None)return false;
        if(!Rules.Allowed(strike,elapsed,buffer))return false;
        if(buffer==Command.Dash){
            if(dashCD>0||!Pay(6))return false;
            Free();dir=i.move.sqrMagnitude>.01f?i.move.normalized:root.forward;
            game.Sfx(Fighter.Cue.Dash,.63f);dash=.22f;dashCD=.45f;invincible=.18f;game.Pulse(Pos,Tint,1.5f);
        }else if(buffer==Command.Teleport){
            if(tpCD>0||!Pay(15))return false;
            Free();warp=.28f;tpCD=1.8f;invincible=.33f;warped=false;
            destination=target!=null?target.Pos-target.root.forward*3.3f:Pos+root.forward*22;
            game.Pulse(Pos,Tint,2);
        }else if(buffer==Command.Transform){
            if(transformCD>0)return false;
            pending=Player?Rules.NextForm(game.save.level,form,energy):3;
            if(pending==form||energy<Moves.Form[pending,6])return false;
            energy-=Moves.Form[pending,6];Free();transformCD=phase=1.5f;invincible=1.6f;
        }else{
            Strike next;
            if(buffer==Command.Blast){if(blastCD>0)return false;next=Strike.blast;}
            else if(buffer==Command.Special){if(specialCD>0)return false;next=Strike.special;}
            else if(buffer==Command.Heavy)next=Strike.heavy;
            else if(counter>0&&target!=null){next=Strike.counter;counter=0;}
            else if(strike!=Strike.None)next=Moves.Get(strike).Next;
            else next=Moves.Light(chain>0?previous:Strike.None,flying||!cc.isGrounded);
            if(next==Strike.None||!Pay(Moves.Get(next).Cost))return false;
            Free();strike=next;hitMask=0;elapsed=beamTick=0;chain=0;Face(Aim);
            if(next<Strike.blast)game.Sfx(Fighter.Cue.Swing,.38f);
            if(next==Strike.blast)blastCD=.35f;
            if(next==Strike.special)specialCD=5;
        }
        velocity=Vector3.zero;buffer=Command.None;return true;
    }
    void Attack(Intent i,float dt)
    {
        if(game.Clashing(this))return;
        var id=strike;var m=Moves.Get(id);
        float old=elapsed;elapsed+=dt;velocity=Vector3.zero;
        if(elapsed<m.Windup)Face(Aim);
        if(id<Strike.blast&&elapsed<m.Windup+m.Active&&target!=null){
            float dist=Vector3.Distance(Pos,target.Pos);
            if(dist>1.65f)velocity=(flying?Aim:root.forward)*Mathf.Min(m.Lunge,(dist-1.65f)/dt);
        }
        if(elapsed>=m.Windup&&old<m.Windup+m.Active){
            if(id==Strike.blast){if(old<m.Windup)game.Fire(this,Aim);}
            else if(id==Strike.special){
                if(!holding&&elapsed>m.Windup+.45f)elapsed=m.Windup+m.Active;
                else if(elapsed-m.Windup+.00001f>=beamTick){beamTick+=.11f;game.Beam(this);}
            }else{
                for(int j=0;j<game.team.Length;j++){
                    var v=game.team[j];
                    if(v==null||!v.Alive||v.Player==Player||(hitMask&(1<<j))!=0)continue;
                    var delta=v.Pos-Pos;
                    if(delta.magnitude>m.Range||Vector3.Dot(root.forward,Flat(delta).normalized)<m.Arc||game.Wall(Pos,v.Pos))continue;
                    hitMask|=1<<j;
                    v.Receive(this,id,delta.normalized);
                    if(strike!=id)return;
                }
            }
        }
        if(Act(i))return;
        if(i.guard&&buffer==Command.None&&Rules.Allowed(id,elapsed,Command.None)&&energy>1){
            Free();blocking=true;guardTime=0;return;
        }
        if(elapsed>=m.Total){previous=id;chain=id<Strike.blast?.5f:0;Free();}
    }
    public void Receive(Combatant a,Strike id,Vector3 direction,float multiplier=1)
    {
        if(!Alive)return;
        if(invincible>0){
            if(dash>0){energy=Mathf.Min(stats.energy,energy+4);game.Pulse(Pos,Color.white,1);}
            return;
        }
        Move m=Moves.Get(id);
        float factor=id<Strike.blast?1+.08f*a.Rank(0):id==Strike.special?1+.1f*a.Rank(1):1;
        float dmg=Stats.Damage(m.Power,id<Strike.blast?a.stats.str:a.stats.ki,stats.def)*multiplier*factor*Random.Range(.95f,1.05f);
        bool guarded=multiplier==1&&blocking&&Vector3.Dot(root.forward,Flat(a.Pos-Pos).normalized)>.1f;
        if(guarded&&Rules.Parry(guardTime,id)){
            a.Stagger(.9f,-a.root.forward*14);counter=1.2f;energy=Mathf.Min(stats.energy,energy+12);
            blocking=false;invincible=.15f;
            if(Player){game.save.progress[4]++;game.Notice("Aparo! Clique esquerdo para contra-atacar");}
            game.Sfx(Fighter.Cue.Parry);game.Pulse(Pos,Color.yellow,2);game.Freeze(.12f);return;
        }
        if(guarded){
            energy-=dmg*.28f;
            if(energy>=0)dmg=Rules.Guard(dmg,Rank(4));
            else{energy=0;guarded=false;}
        }
        hp=Mathf.Max(0,hp-dmg);
        a.combo++;a.comboTime=2.2f;
        if(!guarded){
            a.energy=Mathf.Min(a.stats.energy,a.energy+m.Gain);
            hurtCount++;hurtWindow=1.2f;gauge+=m.Heavy?34:20;
            Vector3 knock=direction*m.Knock+Vector3.up*m.KnockUp;
            if(multiplier>1)knock=direction*40;
            if(gauge>=100&&Alive){
                gauge=hurtCount=0;invincible=.9f;Stagger(.15f,knock);
                if(id<Strike.blast)a.Stagger(.35f,-direction*18);
                a.combo=0;game.Pulse(Pos,Color.white,4);
            }else Stagger(m.Stun*Mathf.Max(.45f,1-.07f*hurtCount),knock);
        }
        game.Impact(a,this,dmg,guarded,m.Hitstop,id);
    }
    public void FinishKnockout(float dt)
    {
        if(!Alive&&knockoutTime<MotionData.Clips["dead"].duration)Animate(dt);
    }
    public void Animate(float dt)
    {
        float t=walkTime;string clip;
        if(!Alive){
            clip="dead";
            t=knockoutTime=Mathf.Min(knockoutTime+dt,MotionData.Clips[clip].duration);
        }
        else if(stun>0){clip="hurt";t=stunAge;}
        else if(strike!=Strike.None){clip=Moves.Get(strike).Id;t=elapsed;}
        else if(phase>0){clip="transform";t=1.5f-phase;}
        else if(warp>0){clip="teleport";t=.28f-warp;}
        else if(dash>0){clip="dash";t=.22f-dash;}
        else if(blocking){clip="block";t=guardTime;}
        else if(charging)clip="charge";
        else if(flying)clip=velocity.magnitude>5?"fly":"hover";
        else if(!cc.isGrounded)clip="air";
        else if(land>0){clip="land";t=MotionData.Clips[clip].duration*(1-land/.14f);}
        else clip=groundSpeed switch {>3.6f=>"run",>.4f=>"walk",_=>"idle"};
        pose.ApplyContact(clip,t,dt,cc,game.ArenaSurface,!flying&&Alive,backing?-groundSpeed:groundSpeed);
    }
    public void StopBeam(){if(strike==Strike.special)Free();}
    public bool Aura=>form>0||charging||phase>0;
}
