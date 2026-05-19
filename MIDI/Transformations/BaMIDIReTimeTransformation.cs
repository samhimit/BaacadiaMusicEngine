namespace Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations
{
    public class BaMIDIReTimeTransformation : BaMIDIReHarmonizeTransformation
    {
        protected override void DoTransformWork(ref BaMIDISequence sequence, BaMIDISequence other)
        {
            if (other.Events == null)
            {
                return;
            }
            BaMIDISequence temp = new BaMIDISequence(other);
            base.DoTransformWork(ref temp, sequence);
            sequence.Events = (BaMIDIEvent[]) temp.Events.Clone();
        }
    }
}
