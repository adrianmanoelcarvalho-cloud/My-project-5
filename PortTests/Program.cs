using System;
using UnityEngine;
static class Checks
{
    static int count;
    static Fighter game;
    static Combatant a,b;
    static void Test(bool ok,string what){if(!ok)throw new Exception(what);count++;}
    static void Setup(){
        game=new Fighter();
        a=game.team[0]=new Combatant(game,new(),new(),-1,game.save.Player);
        b=game.team[1]=new Combatant(game,new(),new(),4,Stats.Enemy(4,1));
        b.root.position=new(0,1,2);b.root.rotation=Quaternion.LookRotation(new(0,0,-1));
        a.target=b;b.target=a;
    }
    static void Run(int n,Command act=Command.None,bool block=false,bool hold=false){
        Intent i=new(){guard=block,hold=hold,action=act};
        a.Queue(i);
        for(int j=0;j<n;j++){a.Tick(i,.01f);a.Animate(.01f);}
    }
    static void Main(){
        Test(Progression.New(true).IsValid()&&Progression.New(false).IsValid(),"fresh profiles");
        Test(!new Progression{skills=null}.IsValid(),"missing skills");
        Test(!new Progression{attrs=new int[2]}.IsValid(),"short attrs");
        Test(!new Progression{progress=new float[7]}.IsValid(),"short missions");
        Test(!new Progression{done=new bool[9]}.IsValid(),"extra flags");
        Test(!new Progression{xp=float.NaN}.IsValid(),"invalid stored XP");
        Test(!new Progression{level=0}.IsValid(),"invalid level");
        var huge=Progression.New(false);
        huge.attrs[0]=100000000;
        Test(!huge.IsValid(),"HP overflow in saved attributes");
        huge=Progression.New(true);
        huge.attrs[1]=1000000000;
        Test(!huge.IsValid(),"energy overflow in saved attributes");
        huge=Progression.New(false);
        huge.attrs[2]=int.MaxValue;huge.points=1;
        Test(!huge.Spend(2,false)&&huge.points==1,"attribute overflow on purchase");
        var bad=Progression.New(false);
        bad.points=-1;
        Test(!bad.Spend(0,false),"negative balance must not buy attributes");
        bad.skillPoints=-1;
        Test(!bad.Spend(0,true),"negative balance must not buy skills");
        bad.Gain(float.NaN);
        Test(bad.xp==0,"invalid XP ignored");
        foreach(var m in Moves.Data){
            Test(Math.Abs(m.Total-MotionData.Clips[m.Id].duration)<.0001,m.Id+" duration");
            Test(!m.Cancel(m.Windup+m.Active+m.Delay-.001f)&&m.Cancel(m.Windup+m.Active+m.Delay+.001f),m.Id+" cancel");
        }
        foreach(var clip in MotionData.Clips.Values){
            float prev=-1;
            foreach(var frame in clip.keys){Test(frame.Length==20&&frame[0]>=prev&&frame[0]<=1,"pose");prev=frame[0];}
        }
        Setup();Run(19,Command.Light);Test(a.strike==Strike.light1&&a.combo==1,"first");
        Run(21,Command.Light);Test(a.strike==Strike.light2,"second");
        Run(26,Command.Light);Test(a.strike==Strike.light3,"third");
        Run(28,Command.Light);Test(a.strike==Strike.light4,"fourth");
        Run(19,Command.Heavy);Test(a.strike==Strike.heavy,"heavy finisher");
        Setup();a.flying=true;Run(18,Command.Light);Test(a.strike==Strike.air1,"air1");
        Run(24,Command.Light);Test(a.strike==Strike.air2,"air2");
        Run(22,Command.Light);Test(a.strike==Strike.air3,"air3");
        Setup();Run(8,block:true);a.Receive(b,Strike.light1,b.Aim);
        Test(a.hp==a.stats.hp&&b.stun>0&&a.counter>0,"parry");Run(1,Command.Light);Test(a.strike==Strike.counter,"counter");
        Setup();Run(25,block:true);a.Receive(b,Strike.light1,b.Aim);Test(a.hp<a.stats.hp&&a.stun<=0,"normal guard");
        Setup();Run(4,Command.Dash);a.Receive(b,Strike.heavy,b.Aim);Test(a.hp==a.stats.hp&&a.dashCD>0&&a.energy==99,"dodge");
        Setup();Run(14,Command.Teleport);Test(a.Pos.z>b.Pos.z&&a.energy==86,"teleport");
        Setup();Run(36,Command.Blast);Test(game.shots==1,"blast");
        Setup();Run(200,Command.Special,hold:true);Test(game.ticks>=10&&game.ticks<=11,"beam");
        Setup();a.energy=1;Run(30,Command.Special);Test(game.ticks==0&&a.strike==Strike.None,"energy gate");
        Setup();Run(160,Command.Transform);Test(a.form==1&&a.stats.str>game.save.Player.str,"ascension");
        Setup();game.save.level=6;a.form=1;Run(160,Command.Transform);Test(a.form==2,"zenith");
        Setup();game.wall=true;Run(36,Command.Light);Test(b.hp==b.stats.hp,"wall");
        Setup();Run(31,Command.Light);Test(a.combo==1,"single hit");
        Setup();Run(6,Command.Light);Run(21,Command.Dash);Test(a.strike==Strike.None&&a.dashCD>0,"dash cancel");
        Setup();Run(10,Command.Light);Run(21,Command.Teleport);Test(a.tpCD>0,"teleport cancel");
        Setup();Run(24,Command.Light);Run(3,block:true);Test(a.blocking,"block cancel");
        Setup();Run(14,Command.Light);Run(11,Command.Heavy);Test(a.strike==Strike.light1,"no early heavy cancel");
        Setup();Run(200,Command.Special);Test(game.ticks==5,"short beam");
        Setup();Run(16,Command.Blast);Run(14,Command.Blast);Test(game.shots==1,"cooldown");
        Setup();Run(24,Command.Dash);a.Receive(b,Strike.light1,b.Aim);Test(a.hp<a.stats.hp,"dodge window ended");
        Setup();Run(25,block:true);a.energy=1;a.Receive(b,Strike.heavy,b.Aim);Test(!a.blocking&&a.stun>0,"guard break");
        Setup();Run(3,block:true);a.Receive(b,Strike.blast,b.Aim);Test(a.counter==0,"no ranged parry");
        Setup();Run(1,Command.Transform);Run(160);Run(160,Command.Transform);Test(a.form==0,"return to base");
        Setup();Run(115);a.hp=0;a.Animate(.01f);
        Test(a.pose.clip=="dead"&&a.pose.seconds<.02f,"KO starts at beginning");
        a.Animate(.25f);Test(a.pose.seconds>=.25f&&a.pose.seconds<.28f,"KO advances after movement stops");
        Setup();var p=game.save;
        Test(p.Player.hp==618&&p.Player.energy==101,"stats");
        p.progress[0]=1;Test(p.Check()==0&&p.Check()==-1&&p.xp==60,"mission once");
        p.Gain(20);Test(p.level==2&&p.skillPoints==1&&p.points==3,"level");
        Test(p.Spend(2,true)&&!p.Spend(2,true)&&p.Spend(3,false),"spend");
        p.Gain(100000000);Test(p.level==50&&p.xp==0,"cap");
        Test(Stats.Count(4)==1&&Stats.Role(4,0)==3&&Stats.Count(7)==3,"waves");
        Console.WriteLine(count+" checks passed");
    }
}

