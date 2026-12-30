using UnityEngine;

// Sample after the animator has applied the root rotation and posed the blade.
public sealed class SpinBladeAfterimage : MonoBehaviour
{
    private const int Capacity = 96;
    private const float Lifetime = .38f;
    private readonly Vector3[] tips = new Vector3[Capacity], inside = new Vector3[Capacity];
    private readonly Vector2[] uv = new Vector2[Capacity * 2];
    private readonly float[] distances = new float[Capacity];
    private readonly float[] times = new float[Capacity];
    private readonly Vector3[] vertices = new Vector3[Capacity * 2];
    private readonly Color[] colors = new Color[Capacity * 2];
    private int first, count;
    private float clock;
    private bool emitting;
    private Mesh mesh;
    private MeshRenderer surface;
    private Material material;
    private LineRenderer bladeLight;
    private float endTime;
    private WeaponBlade blade;
    private HitFeedback feedback;

    public static SpinBladeAfterimage Create(WeaponBlade weapon, HitFeedback feedback)
    {
        var go = new GameObject("Third swing blade afterimage");
        go.transform.SetParent(feedback.transform, false);
        var trail = go.AddComponent<SpinBladeAfterimage>();
        trail.blade = weapon;
        trail.feedback = feedback;
        trail.mesh = new Mesh { name = "Blade afterimage" };
        trail.mesh.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh = trail.mesh;
        trail.surface = go.AddComponent<MeshRenderer>();
        trail.material = new Material(Resources.Load<Shader>("SpinBladeAfterimage"));
        trail.material.SetTexture("_Strands", feedback.ThirdArcTexture);
        trail.surface.sharedMaterial = trail.material;
        trail.surface.sortingOrder = 32001;
        var lightObject = new GameObject("Swinging blade light");
        lightObject.transform.SetParent(go.transform, false);
        var light = trail.bladeLight = lightObject.AddComponent<LineRenderer>();
        light.sharedMaterial = trail.material;
        var bladeProperties = new MaterialPropertyBlock();
        bladeProperties.SetFloat("_BladeCore", 1f);
        light.SetPropertyBlock(bladeProperties);
        light.sortingOrder = 32001;
        light.useWorldSpace = true;
        light.alignment = LineAlignment.View;
        light.positionCount = 2;
        light.startWidth = .024f;
        light.endWidth = .044f;
        light.numCapVertices = 3;
        light.enabled = false;
        trail.mesh.vertices = trail.vertices;
        var indices = new int[(Capacity-1)*6];
        for (int i=0;i<Capacity-1;i++)
        {
            int k=6*i, v=2*i;
            indices[k]=v; indices[k+1]=v+1; indices[k+2]=v+2;
            indices[k+3]=v+2; indices[k+4]=v+1; indices[k+5]=v+3;
        }
        trail.mesh.triangles = indices;
        return trail;
    }

    public void Begin() { count=first=0; clock=0; emitting=true; enabled=true; surface.enabled=false; }
    public void End() { emitting=false; endTime=clock; }

    private void LateUpdate()
    {
        if (feedback.IsHitStop) return;
        clock += Time.deltaTime;
        while (count>0 && clock-times[first]>=Lifetime) { first=(first+1)%Capacity; count--; }
        if (emitting)
        {
            blade.GetCapsule(out var root,out var tip);
            bladeLight.SetPosition(0, Vector3.Lerp(root,tip,.18f));
            bladeLight.SetPosition(1, tip);
            bladeLight.enabled = true;
            int last=(first+count+Capacity-1)%Capacity;
            if (count==0 || (tips[last]-tip).sqrMagnitude>.000001f)
            {
                if (count==Capacity) { first=(first+1)%Capacity; count--; }
                int slot=(first+count++)%Capacity;
                distances[slot] = count==1 ? 0f : distances[last]+Vector3.Distance(tips[last],tip);
                times[slot]=clock; tips[slot]=tip; inside[slot]=Vector3.LerpUnclamped(tip,root,1.5f);
            }
        }
        float lightAlpha = emitting ? 1f : Mathf.Clamp01(1f-(clock-endTime)/.075f);
        bladeLight.startColor = new Color(.55f,.54f,1f,.5f*lightAlpha);
        bladeLight.endColor = new Color(1f,.96f,1f,lightAlpha);
        if (lightAlpha <= 0f) bladeLight.enabled = false;
        surface.enabled=count>=2;
        if (!surface.enabled) { if (!emitting && count==0) enabled=false; return; }
        float length = Mathf.Max(.00001f, distances[(first+count-1)%Capacity]-distances[first]);
        for(int i=0;i<Capacity;i++)
        {
            int k=(first+Mathf.Min(i,count-1))%Capacity;
            float life=Mathf.Clamp01(1-(clock-times[k])/Lifetime);
            vertices[2*i]=transform.InverseTransformPoint(tips[k]);
            vertices[2*i+1]=transform.InverseTransformPoint(inside[k]);
            float u = (distances[k]-distances[first])/length;
            uv[2*i] = new Vector2(u,1);
            uv[2*i+1] = new Vector2(u,0);
            colors[2*i]=new Color(1,1,1,life);
            colors[2*i+1]=colors[2*i];
        }
        mesh.vertices=vertices; mesh.uv=uv; mesh.colors=colors; mesh.RecalculateBounds();
    }

    private void OnDisable() { count=0; emitting=false; if(surface)surface.enabled=false; if(bladeLight)bladeLight.enabled=false; }
    private void OnDestroy() { if(mesh)Destroy(mesh); if(material)Destroy(material); }
}
