// Converted from src/game/combat/moves.ts and progression/data.ts.
public enum Strike { light1, light2, light3, light4, air1, air2, air3, heavy, counter, blast, special, None }
public sealed class Move
{
    public readonly string Id;
    public readonly float Windup;
    public readonly float Active;
    public readonly float Recover;
    public readonly float Power;
    public readonly float Range;
    public readonly float Arc;
    public readonly float Knock;
    public readonly float KnockUp;
    public readonly float Stun;
    public readonly float Lunge;
    public readonly float Hitstop;
    public readonly float Cost;
    public readonly float Gain;
    public readonly float Delay;
    public readonly Strike Next;
    public readonly bool Heavy;
    public Move(string Id, float Windup,float Active,float Recover,float Power,float Range,float Arc,float Knock,float KnockUp,float Stun,float Lunge,float Hitstop,float Cost,float Gain,float Delay,Strike Next,bool Heavy)
    {
        this.Id=Id;
        this.Windup=Windup;
        this.Active=Active;
        this.Recover=Recover;
        this.Power=Power;
        this.Range=Range;
        this.Arc=Arc;
        this.Knock=Knock;
        this.KnockUp=KnockUp;
        this.Stun=Stun;
        this.Lunge=Lunge;
        this.Hitstop=Hitstop;
        this.Cost=Cost;
        this.Gain=Gain;
        this.Delay=Delay;
        this.Next=Next;
        this.Heavy=Heavy;
    }
    public float Total => Windup + Active + Recover;
    public bool Cancel(float t) => t >= Windup + Active + Delay;
}
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
public static class Moves
{
    public static readonly Move[] Data = {
        new("light1", 0.11f, 0.09f, 0.17f, 4f, 3.4f, 0.2f, 7f, 0f, 0.3f, 34f, 0.04f, 0f, 3f, 0.04f, Strike.light2, false),
        new("light2", 0.1f, 0.09f, 0.17f, 4.2f, 3.4f, 0.2f, 7f, 0f, 0.3f, 34f, 0.04f, 0f, 3f, 0.04f, Strike.light3, false),
        new("light3", 0.13f, 0.09f, 0.2f, 4.8f, 3.6f, 0.2f, 10f, 0f, 0.34f, 36f, 0.045f, 0f, 3f, 0.04f, Strike.light4, false),
        new("light4", 0.17f, 0.1f, 0.36f, 7.5f, 3.8f, 0.1f, 26f, 4f, 0.6f, 40f, 0.07f, 0f, 5f, 0.06f, Strike.None, true),
        new("air1", 0.1f, 0.09f, 0.16f, 4.4f, 3.6f, 0.25f, 6f, 3f, 0.32f, 28f, 0.045f, 0f, 3f, 0.04f, Strike.air2, false),
        new("air2", 0.11f, 0.1f, 0.18f, 5.2f, 3.8f, 0.3f, 8f, 2f, 0.36f, 30f, 0.05f, 0f, 3f, 0.04f, Strike.air3, false),
        new("air3", 0.16f, 0.12f, 0.34f, 8.5f, 4f, 0.15f, 22f, -8f, 0.6f, 44f, 0.08f, 0f, 5f, 0.06f, Strike.None, true),
        new("heavy", 0.36f, 0.11f, 0.42f, 13f, 4.2f, 0f, 34f, -4f, 0.8f, 42f, 0.09f, 6f, 6f, 0.08f, Strike.None, true),
        new("counter", 0.06f, 0.1f, 0.3f, 11f, 4.5f, -0.5f, 30f, 6f, 0.9f, 0f, 0.12f, 0f, 10f, 0.1f, Strike.None, true),
        new("blast", 0.15f, 0.05f, 0.22f, 8f, 0f, 0f, 14f, 0f, 0.35f, 0f, 0.06f, 8f, 0f, 0.05f, Strike.None, false),
        new("special", 0.7f, 1.15f, 0.5f, 5.2f, 0f, 0f, 16f, 0f, 0.3f, 0f, 0.1f, 45f, 0f, 0.1f, Strike.None, true),
    };
    public static Move Get(Strike id) => Data[(int)id];
    public static Strike Light(Strike prev, bool air)
    {
        if(prev!=Strike.None && (prev>=Strike.air1 && prev<=Strike.air3)==air && Get(prev).Next!=Strike.None)
            return Get(prev).Next;
        return air ? Strike.air1 : Strike.light1;
    }
    public static readonly string[] MissionNames = {"Primeiro Sangue","Caçador de Arena","Maestro dos Combos","Piloto de Tempestade","Defesa Perfeita","Ascensão","Sobrevivente","Treino Intensivo"};
    public static readonly int[] Goals = {1,10,10,3000,5,3,5,5000};
    public static readonly int[] Rewards = {60,300,220,260,240,350,500,260};
    public static readonly string[] Skills = {"Maestria Brutal","Lança Nova+","Eficiência de Ki","Voo Veloz","Guarda de Ferro","Fluxo Contínuo"};
    public static readonly int[] Caps = {5,5,5,5,3,5};
    public static readonly string[] Attr = {"Vitalidade (Vida)","Resistência (Energia)","Força","Defesa","Velocidade","Poder Energético"};
    public static readonly string[] Forms = {"Forma Base","Ascensão Astral","Surto Zênite","Fúria Abissal"};
    // power, defense, speed, regen, max energy, drain, entry
    public static readonly float[,] Form = {
        {1f,1f,1f,1f,1f,0f,0f},
        {1.5f,1.35f,1.25f,0.5f,1.1f,4.2f,25f},
        {2.2f,1.8f,1.5f,0.3f,1.25f,8f,40f},
        {1.5f,1.3f,1.2f,1f,1f,0f,20f},
    };
}
