using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public enum MasterDoorwayStep { Approach, Wait, Exit, Outside }

public sealed class MasterDoorwayClip : PlayableAsset, ITimelineClipAsset
{
    public MasterDoorwayStep step;
    public ClipCaps clipCaps => ClipCaps.None;
    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        var playable = ScriptPlayable<StepBehaviour>.Create(graph);
        playable.GetBehaviour().step = step;
        return playable;
    }
    public sealed class StepBehaviour : PlayableBehaviour { public MasterDoorwayStep step; }
}
