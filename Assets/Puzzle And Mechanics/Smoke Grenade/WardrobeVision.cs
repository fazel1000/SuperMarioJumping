using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Own a temporary override; never mutate the level's shared volume profile.
internal sealed class WardrobeVision
{
    Volume volume;
    VolumeProfile profile;
    DepthOfField blur;
    float nextPulse, start, duration;
    readonly System.Random timing = new System.Random();
    float Wait() => 4f + (float)timing.NextDouble()*5f;

    void Create()
    {
        var host=new GameObject("Wardrobe vision");
        host.layer=0;
        volume=host.AddComponent<Volume>();
        volume.isGlobal=true;
        volume.priority=500f;
        volume.weight=0;
        profile=ScriptableObject.CreateInstance<VolumeProfile>();
        volume.sharedProfile=profile;
        var color=profile.Add<ColorAdjustments>();
        color.postExposure.Override(-.43f);
        var vignette=profile.Add<Vignette>();
        vignette.intensity.Override(.32f);
        vignette.smoothness.Override(.58f);
        blur=profile.Add<DepthOfField>();
        blur.mode.Override(DepthOfFieldMode.Gaussian);
        blur.gaussianStart.Override(.24f);
        blur.gaussianEnd.Override(1.65f);
        blur.active=false;
    }
    internal void Frame(float shade,bool inside)
    {
        if(shade<=0){Clear();return;}
        if(!volume)Create();
        volume.enabled=true;
        volume.weight=Mathf.Clamp01(shade);
        blur.active=false;
        if(!inside){duration=0;nextPulse=0;return;}
        float now=Time.time;
        if(nextPulse==0)nextPulse=now+Wait();
        if(now>=nextPulse)
        {
            start=now;
            duration=.8f+(float)timing.NextDouble()*.55f;
            nextPulse=now+duration+Wait();
        }
        if(duration<=0 || now-start>=duration)return;
        float pulse=Mathf.Sin(Mathf.PI*(now-start)/duration);
        blur.gaussianMaxRadius.Override(1.05f*pulse*pulse);
        blur.active=pulse>.15f;
    }
    internal void Clear()
    {
        if(volume){volume.weight=0;volume.enabled=false;}
        nextPulse=duration=0;
    }
    internal void Dispose()
    {
        Clear();
        if(volume)Object.Destroy(volume.gameObject);
        if(profile)
        {
            foreach(var part in profile.components)if(part)Object.Destroy(part);
            Object.Destroy(profile);
        }
    }
}
