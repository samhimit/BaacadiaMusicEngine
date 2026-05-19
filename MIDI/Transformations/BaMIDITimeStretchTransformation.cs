namespace Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations
{
    public class BaMIDITimeStretchTransformation : BaMIDITransformDefinition
    {
        public float speed;

        protected override void DoTransformWork(ref BaMIDISequence sequence, BaMIDISequence other)
        {
            for (int i = 0; i < sequence.Events.Length; ++i)
            {
                sequence.Events[i].NoteLength *= speed;
                sequence.Events[i].NoteStart *= speed;
            }
        }
    }
}
