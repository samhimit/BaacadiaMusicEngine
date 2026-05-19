namespace Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations
{
    public class BaMIDITimeLagTransformation : BaMIDITransformDefinition
    {
        public float intensity = 0.2f;
        protected override void DoTransformWork(ref BaMIDISequence sequence, BaMIDISequence other)
        {
            for (int i = 0; i < sequence.Events.Length; ++i)
            {
                sequence.Events[i].NoteStart += (intensity * sequence.Events[i].NoteStart);
            }
        }
    }
}
