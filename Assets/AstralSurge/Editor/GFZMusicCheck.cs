using UnityEditor;
using UnityEngine;
using System;
using System.IO;
public static class GFZMusicCheck
{
    const string Report="Library/GFZMusicCheck.txt";
    [MenuItem("Astral Surge/Test soundtrack")]
    static void Check()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var owner=new GameObject("Test GFZ Music"){hideFlags=HideFlags.HideAndDontSave};
        try {
            var score=new ArenaMusic(owner,.6f);
            var s=owner.GetComponents<AudioSource>();
            string log="";
            foreach(var a in s){
                if(!a.clip || !a.loop || a.clip.length<1)throw new Exception("clip");
                var pcm=new float[8192];
                if(!a.clip.GetData(pcm,(int)(a.clip.samples*.4f)) || !Array.Exists(pcm,v=>Math.Abs(v)>.001f))throw new Exception("PCM "+a.clip.name);
                log+=a.clip.name+" "+a.clip.length+"s PCM OK\n";
            }
            score.StartWave(false);score.Pause(false);score.Tick(2);
            if(s[0].volume<.59f)throw new Exception("combat");
            log+="Combat isPlaying="+s[0].isPlaying+"\n";
            score.Pause(true);if(s[0].isPlaying)throw new Exception("pause");
            score.Pause(false);log+="Resume="+s[0].isPlaying+"\n";
            score.StartWave(true);score.Tick(.625f);
            if(Math.Abs(s[0].volume-.3f)>.001f||Math.Abs(s[1].volume-.3f)>.001f)throw new Exception("fade");
            score.Tick(1);score.BossHealth(.51f);score.Tick(2);
            if(s[1].volume<.59f)throw new Exception("boss");
            log+="Boss isPlaying="+s[1].isPlaying+"\n";
            score.BossHealth(.5f);score.Tick(2);score.SetVolume(.4f);
            if(s[2].volume<.39f||s[2].volume>.41f||s[1].volume>0)throw new Exception("final");
            log+="Finale isPlaying="+s[2].isPlaying+"\n";
            score.Stop();foreach(var a in s)if(a.isPlaying||a.volume>0)throw new Exception("stop");
            File.WriteAllText(Report,log+"PASS"); Debug.Log(log+"PASS");
        }catch(Exception e){Debug.LogException(e);}
        finally{UnityEngine.Object.DestroyImmediate(owner);}
    }
}