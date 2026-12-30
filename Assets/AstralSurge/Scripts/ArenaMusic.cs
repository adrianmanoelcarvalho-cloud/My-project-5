using UnityEngine;

public sealed class ArenaMusic
{
    public enum Track { Combat, Boss, Finale }
    static readonly string[] Paths = { "Ascension_Strike", "Boss_103", "Beyond_the_Final_Breath" };
    readonly AudioSource[] sources = new AudioSource[3];
    readonly float[] gains = new float[3];
    int current = -1;
    float volume;

    public ArenaMusic(GameObject owner, float level)
    {
        volume = Mathf.Clamp01(level);
        for (int i = 0; i < sources.Length; i++)
        {
            var source = sources[i] = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.loop = true;
            source.volume = 0;
            source.clip = Resources.Load<AudioClip>("GFZMusic/" + Paths[i]);
            if (!source.clip) Debug.LogError("GFZ missing music: " + Paths[i]);
        }
    }

    public void StartWave(bool boss) => Select(boss ? Track.Boss : Track.Combat);

    public void BossHealth(float fraction)
    {
        if (current == (int)Track.Boss && fraction <= .5f) Select(Track.Finale);
    }

    void Select(Track track)
    {
        int index = (int)track;
        if (index == current || !sources[index].clip) return;
        current = index;
        if (!sources[index].isPlaying) sources[index].Play();
        Debug.Log("GFZ music: " + sources[index].clip.name);
    }

    public void Tick(float dt)
    {
        for (int i = 0; i < sources.Length; i++)
        {
            float target = current == i ? 1 : 0;
            if (target == gains[i]) continue;
            gains[i] = Mathf.MoveTowards(gains[i], target, dt / 1.25f);
            sources[i].volume = volume * gains[i];
            if (gains[i] == 0) sources[i].Stop();
        }
    }

    public void SetVolume(float level)
    {
        volume = Mathf.Clamp01(level);
        for (int i = 0; i < sources.Length; i++) sources[i].volume = volume * gains[i];
    }

    public void Pause(bool paused)
    {
        foreach (var source in sources)
            if (paused) source.Pause(); else source.UnPause();
    }

    public void Stop()
    {
        current = -1;
        for (int i = 0; i < sources.Length; i++)
        {
            sources[i].Stop();
            sources[i].volume = gains[i] = 0;
        }
    }
}