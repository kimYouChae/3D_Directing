using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[TrackBindingType(typeof(MasterDoorwayPath))]
[TrackClipType(typeof(MasterDoorwayClip))]
public sealed class MasterDoorwayTrack : TrackAsset
{
    public override Playable CreateTrackMixer(PlayableGraph graph, GameObject owner, int inputCount) =>
        ScriptPlayable<Mixer>.Create(graph, inputCount);

    public sealed class Mixer : PlayableBehaviour
    {
        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            if (!(playerData is MasterDoorwayPath path)) return;
            for (int i = 0; i < playable.GetInputCount(); i++)
            {
                if (playable.GetInputWeight(i) <= 0) continue;
                var input = (ScriptPlayable<MasterDoorwayClip.StepBehaviour>)playable.GetInput(i);
                path.Sample(input.GetBehaviour().step, Mathf.Clamp01((float)(input.GetTime() / input.GetDuration())));
                return;
            }
        }
    }
}
