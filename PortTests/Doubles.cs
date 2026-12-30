// Test doubles only. Flat floor, deterministic damage and no rendering.
using System;
using UnityEngine;
namespace UnityEngine {
 public struct Vector3 {
    public float x,y,z;
    public Vector3(float a,float b,float c){x=a;y=b;z=c;}
    public static Vector3 zero=>default;
    public static Vector3 up=>new(0,1,0);
    public float magnitude=>MathF.Sqrt(sqrMagnitude);
    public float sqrMagnitude=>Dot(this,this);
    public Vector3 normalized=>magnitude>0?this*(1/magnitude):default;
    public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
    public static Vector3 operator -(Vector3 a)=>a*(-1);
    public static Vector3 operator -(Vector3 a,Vector3 b)=>a+(-b);
    public static Vector3 operator *(Vector3 a,float b)=>new(a.x*b,a.y*b,a.z*b);
    public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
    public static float Distance(Vector3 a,Vector3 b)=>(a-b).magnitude;
    public static Vector3 ClampMagnitude(Vector3 a,float n)=>a.magnitude>n?a.normalized*n:a;
    public static Vector3 Lerp(Vector3 a,Vector3 b,float t)=>a+(b-a)*Mathf.Clamp01(t);
 }
 public struct Quaternion {
    public Vector3 forward;
    public static Quaternion LookRotation(Vector3 v)=>new(){forward=v.normalized};
 }
 public class Mesh {
    public string name;
    public static implicit operator bool(Mesh mesh)=>mesh!=null;
 }
 public class SkinnedMeshRenderer { public Mesh sharedMesh; }
 public class Transform {
    public SkinnedMeshRenderer skin;
    public bool TryGetComponent<T>(out T value) where T:class { value=skin as T;return value!=null; }
    public Vector3 position=Vector3.up;
    public Quaternion rotation=Quaternion.LookRotation(new Vector3(0,0,1));
    public Vector3 forward=>rotation.forward;
 }
 public enum CollisionFlags { Sides=1,Above=2,Below=4 }
 public class CharacterController {
    public Transform transform=new();
    public bool isGrounded=>transform.position.y<=1;
    public CollisionFlags Move(Vector3 d){transform.position+=d;transform.position.y=MathF.Max(1,transform.position.y);return isGrounded?CollisionFlags.Below:0;}
 }
 public struct Color {
    public Color(float a,float b,float c){}
    public static Color yellow,white;
 }
 public static class Mathf {
    public static float Clamp(float a,float b,float c)=>Math.Clamp(a,b,c);
    public static float Clamp01(float a)=>Clamp(a,0,1);
    public static float Min(float a,float b)=>Math.Min(a,b);
    public static float Max(float a,float b)=>Math.Max(a,b);
    public static float Exp(float a)=>MathF.Exp(a);
 }
 public static class Random { public static float Range(float a,float b)=>(a+b)/2; }
}
public class FightPose {
 public string clip;
 public float seconds;
 public FightPose(Transform model){}
 public void ApplyContact(string id,float time,float dt,CharacterController cc,object arena,bool ground,float speed)=>Apply(id,time,dt);
 public void Apply(string id,float time,float dt){clip=id;seconds=time;if(!MotionData.Clips.ContainsKey(id))throw new Exception(id);}
}
public class Fighter {
 public enum Cue { Transform, Warp, Dash, Swing, Parry }
 public void Sfx(Cue cue,float gain=1f){}
 public object ArenaSurface=>null;
 public Progression save=new();
 public Combatant[] team=new Combatant[2];
 public bool locked,wall;
 public int shots,ticks;
 public void Place(CharacterController cc,Vector3 d,bool fly){cc.transform.position=d;}
 public void Pulse(Vector3 p,Color c,float size){}
 public void Notice(string text){}
 public void Freeze(float time){}
 public bool Wall(Vector3 a,Vector3 b)=>wall;
 public void Fire(Combatant a,Vector3 d)=>shots++;
 public void Beam(Combatant a)=>ticks++;
 public bool Clashing(Combatant a)=>false;
 public void Impact(Combatant a,Combatant v,float dmg,bool block,float hitstop,Strike id){}
}
