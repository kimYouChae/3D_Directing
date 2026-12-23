using System.Collections;
using UnityEngine;

public sealed class FinalBlowEffect : MonoBehaviour
{
    const float Hold = .06f;
    const float SlowDuration = .4f;
    ClearCut cut;
    SpriteRenderer flash;
    Texture2D texture;
    Sprite sprite;
    public bool Playing { get; private set; }

    public void Play(Vector3 point)
    {
        if (Playing) return;
        Playing = true;
        if (!flash) BuildFlash();
        var cam = Camera.main;
        flash.transform.position = point;
        if (cam)
        {
            var towardCamera = (cam.transform.position - point).normalized;
            flash.transform.position += towardCamera * .06f;
            flash.transform.rotation = cam.transform.rotation * Quaternion.Euler(0,0,24);
        }
        flash.transform.localScale = Vector3.one;
        flash.color = Color.white;
        flash.enabled = true;
        FinalBlowClock.Begin();
        if (!cut) { cut = new GameObject("CLEAR cut").AddComponent<ClearCut>(); cut.transform.SetParent(transform,false); }
        cut.Begin(point);
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        float start = Time.unscaledTime;
        bool playedClear = false;
        while (Time.unscaledTime - start < ClearCut.Duration)
        {
            float elapsed = Time.unscaledTime - start;
            float t = Mathf.Clamp01((elapsed - Hold) / SlowDuration);
            if (elapsed >= .87f)
            {
                Time.timeScale = .005f;
                if (!playedClear)
                {
                    SoundManager.Instance.PlaySFX(SFXType.Clear);
                    playedClear = true;
                }
            }
            else if (elapsed >= Hold + SlowDuration) Time.timeScale = Mathf.Lerp(.3f,.005f,(elapsed-Hold-SlowDuration)/(.87f-Hold-SlowDuration));
            else if (elapsed >= Hold) Time.timeScale = .3f;
            cut.Sample((float)cut.TimePosition);
            flash.color = new Color(1,1,1,1 - Mathf.SmoothStep(0,1,t));
            flash.transform.localScale = Vector3.one * Mathf.Lerp(1f,1.38f,t);
            yield return null;
        }
        Finish();
    }

    void BuildFlash()
    {
        const int size = 192;
        texture = new Texture2D(size,size,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size*size];
        for (int y=0;y<size;y++)
        for (int x=0;x<size;x++)
        {
            float u=(2*x+1f)/size-1, v=(2*y+1f)/size-1;
            float r=Mathf.Sqrt(u*u+v*v);
            float core=Mathf.Exp(-r*r*160);
            float rays=Mathf.Pow(Mathf.Abs(Mathf.Cos(3*Mathf.Atan2(v,u))),22)*Mathf.Exp(-r*5);
            float slash=Mathf.Exp(-Mathf.Abs(v)*54)*Mathf.Pow(Mathf.Max(0,1-Mathf.Abs(u)),.7f);
            float energy=Mathf.Clamp01(core+slash+rays);
            Color color=Color.Lerp(new Color(1,.28f,.065f),new Color(1,.97f,.82f),energy);
            color.a=Mathf.Clamp01(energy+Mathf.Exp(-r*7)*.38f)*Mathf.Clamp01((1-r)*12);
            pixels[y*size+x]=color;
        }
        texture.SetPixels32(pixels);texture.Apply(false,true);
        sprite=Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,105,0,SpriteMeshType.FullRect);
        flash=new GameObject("Final blow flash").AddComponent<SpriteRenderer>();
        flash.transform.SetParent(transform,true);
        flash.sprite=sprite;
        flash.sortingOrder=12;
    }

    void Finish()
    {
        if (!Playing) return;
        Playing=false;
        flash.enabled=false;
        if (cut) cut.End();
        FinalBlowClock.End();
    }

    void OnDisable(){StopAllCoroutines();Finish();}
    void OnDestroy(){if(sprite) Destroy(sprite);if(texture) Destroy(texture);}
}
