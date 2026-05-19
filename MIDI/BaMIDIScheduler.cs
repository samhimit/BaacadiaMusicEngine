using System;
using System.Collections.Generic;
using System.Linq;
using GameLogic.Runtime.Audio.MIDI;
using GameLogic.Runtime.Audio.Mimicry;
using JetBrains.Annotations;
using Melanchall.DryWetMidi.Core;
using UnityEngine;
using Event = AK.Wwise.Event;

namespace Baacadia.GameLogic.Runtime.Audio.MIDI
{
    public enum BaClockIndex
    {
        Default,
        Noise,
        Testing
    }
    
    public enum BaSubdivision
    {
        Beat,
        Fraction,
        Grid
    }

    // this is so gross I kind of hate it, at the end of the day a MIDIMoment is the definition of a sample where a midi sequence begins that is it don't try to push it
    public struct BaMIDIMoment
    {
        public readonly BaClockIndex ClockIndex;
        public readonly BaSubdivision Subdivision;
        public int GridIndex;
        public ulong Fraction;

        public BaMIDIMoment(int gridIndex, BaClockIndex clockIndex = BaClockIndex.Default)
        {
            Fraction = 1;
            Subdivision = BaSubdivision.Grid;
            ClockIndex = clockIndex;
            GridIndex = gridIndex;
        }
        
        public BaMIDIMoment(ulong fraction, BaClockIndex clockIndex = BaClockIndex.Default)
        {
            Fraction = fraction;
            Subdivision = BaSubdivision.Fraction;
            ClockIndex = clockIndex;
            GridIndex = -1;
        }
        
        [Pure] public ulong GetSampleOffsetToStart()
        {
            return Subdivision switch
            {
                BaSubdivision.Beat => GetMIDIClock().CalculateSampleOffsetToNextBeat(),
                BaSubdivision.Fraction => GetMIDIClock().CalculateSampleOffsetToNextFraction(Fraction),
                BaSubdivision.Grid => GetMIDIClock().CalculateSampleOffsetToNextGrid(GridIndex),
                _ => GetMIDIClock().CalculateSampleOffsetToNextBeat()
            };
        }
        
        [Pure] public ulong GetSampleAtStart()
        {
            return Subdivision switch
            {
                BaSubdivision.Beat => GetMIDIClock().CalculateNextBeat(),
                BaSubdivision.Fraction => GetMIDIClock().CalculateNextFraction(Fraction),
                BaSubdivision.Grid => GetMIDIClock().CalculateNextGrid(GridIndex),
                _ => GetMIDIClock().CalculateNextBeat()
            };
        }

        public readonly BaMIDIClock GetMIDIClock()
        {
            return BaMIDIScheduler.Ins.GetMIDIClock(ClockIndex);
        }
    }

    public class BaScheduledMIDISequence
    {
        public enum SequenceState
        {
            Playing,
            Stopping,
            Finished
        }

        public static int INVALID_ID = -1;
        public static int usedIds = 0;
        // Timestamp is when the motif is scheduled to start
        public int ID;
        public SequenceState State = SequenceState.Playing;
        public ulong StartSample;
        public ulong EndSample = ulong.MaxValue;
        public ulong StoppedSample = ulong.MaxValue;
        public GameObject AkComponent;
        public AK.Wwise.Event AkEvent;
        public BaMIDISequence MIDISequence;
        public short StartingDegree;
        public BaMIDIMoment MIDIMoment;
        public BaAudibleSoundType MotifType;
        public uint AkPlayingID;
        public ulong ScheduledUpToSample;
        public BaMIDISequenceFinishedDelegate OnSequenceFinished;
        public BaMIDINotesPostedDelegate OnNotesPosted;
        public double BeatOffset;
        public short BaacDegree;

        public readonly List<AkMIDIPost> PostedOns = new List<AkMIDIPost>();
        public readonly List<AkMIDIPost> PostedOffs = new List<AkMIDIPost>();
        
        
        public BaScheduledMIDISequence(GameObject akComponent, AK.Wwise.Event akEvent, BaMIDISequence midiSequence, short startingDegree, BaMIDIMoment midiMoment,BaAudibleSoundType type)
        {
            ID = ++usedIds;
            AkComponent = akComponent;
            AkEvent = akEvent;
            MIDISequence = new BaMIDISequence(midiSequence); // ~~could be a problem bc we aren't doing a deep copy here~~ fuck it make a copy
            StartingDegree = startingDegree;
            MIDIMoment = midiMoment;
            MotifType = type;
            StartSample = midiMoment.GetSampleAtStart();
            // extra processing to stop desyncing from tempo changes (only needed for grids)
            if (StartSample > BaMIDIScheduler.Ins.GetScheduleUpToSample() && midiMoment.Subdivision == BaSubdivision.Grid)
            {
                StartSample = midiMoment.GetMIDIClock().GetPrevGridBeat(midiMoment.GridIndex);
                BeatOffset = midiMoment.GetMIDIClock().GetGridLength(midiMoment.GridIndex);
            }
            else
            {
                BeatOffset = 0.0; // just to be sure
            }
            
            AkPlayingID = AkUnitySoundEngine.AK_INVALID_PLAYING_ID;
            ScheduledUpToSample = 0; // extra sure
            
        }

        public BaScheduledMIDISequence(BaScheduledMIDISequence other)
        {
            ID = ++usedIds;
            AkComponent = other.AkComponent;
            AkEvent = other.AkEvent;
            MIDISequence = new BaMIDISequence(other.MIDISequence);
            StartingDegree = other.StartingDegree;
            MIDIMoment = other.MIDIMoment;
            MotifType = other.MotifType;
            StartSample = other.StartSample;
            AkPlayingID = AkUnitySoundEngine.AK_INVALID_PLAYING_ID;
            ScheduledUpToSample = 0; // might be an issue but idt so
            BeatOffset = other.BeatOffset;
        }
    }
    
    public class BaMIDIScheduler : MonoBehaviour
    {
        public static BaMIDIScheduler Ins { get; private set; }
        
        private List<BaMIDIClock> _midiClocks;
        private uint _sampleRate;
        private uint _samplesPerBuffer;
        private readonly ulong _scheduleLookAheadTime = 6000;
        private ulong _scheduledUpTo = 0;
        private ulong _oldestScheduledSample = 0;
        private List<BaScheduledMIDISequence> _scheduledSequences;
        private Dictionary<AK.Wwise.Event, int> _playingSequencesByEvent;
        [SerializeField] private BaVoiceLimitMap _maxPlaybackOverrides;
        public static event BaScheduledMIDIDelegate OnMIDIScheduled;
        
        private void Awake()
        {
            if (Ins == null)
            {
                Ins = this;
                // init audio settings
                AkAudioSettings audioSettings = new AkAudioSettings();
                AkUnitySoundEngine.GetAudioSettings(audioSettings);
                _samplesPerBuffer = audioSettings.uNumSamplesPerFrame;
                _sampleRate = AkUnitySoundEngine.GetSampleRate();
                _midiClocks = new List<BaMIDIClock> { new BaMIDIClock(), new BaMIDIClock(), new BaMIDIClock() };
                _midiClocks[2].SetStartingTempo(64);
                _midiClocks[2].AddTempoChange(54.0,24.0);
                _scheduledSequences = new List<BaScheduledMIDISequence>();
                _playingSequencesByEvent = new Dictionary<Event, int>();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        // save our sanity and clear all the midi events
        public void OnDestroy()
        {
            if (this == Ins)
            {
                AkUnitySoundEngine.StopMIDIOnEvent();
            }
        }

        public void LateUpdate()
        {
            ulong curTime = AkUnitySoundEngine.GetSampleTick();
            
            _scheduledUpTo = curTime + _scheduleLookAheadTime;
            ulong oldestSampleThisFrame = GetOldestRelevantGrid();
            for(int i = 0; i < _scheduledSequences.Count; ++i)
            {
                var sequence = _scheduledSequences[i];
                ulong prevScheduledUpTo = sequence.ScheduledUpToSample;
                sequence.ScheduledUpToSample = _scheduledUpTo;
                oldestSampleThisFrame = Math.Min(oldestSampleThisFrame, sequence.StartSample);
                
                // get the time locked version
                List<AkMIDIPost> midiPostList = sequence.MIDISequence.GetAsMIDIList(sequence.MIDIMoment.GetMIDIClock(), sequence.StartSample, sequence.StartingDegree, sequence.BeatOffset);
                
                // process stopping sequences
                if (sequence.State == BaScheduledMIDISequence.SequenceState.Stopping)
                {
                    Dictionary<byte, int> notesPlayed = new Dictionary<byte, int>();
                    foreach (var post in midiPostList)
                    {
                        if (post.byType == AkMIDIEventTypes.NOTE_ON &&
                            post.uOffset < sequence.StoppedSample)
                        {
                            // we scheduled this note on and need to turn it off
                            if (notesPlayed.ContainsKey(post.byOnOffNote))
                            {
                                notesPlayed[post.byOnOffNote] += 1;
                            }
                            else
                            {
                                notesPlayed.Add(post.byOnOffNote,1);
                            }
                        }
                    }
                    
                    // trust that we've maintained an order in the akmidipost list
                    midiPostList.RemoveAll(delegate(AkMIDIPost post)
                    {
                        if(post.byType == AkMIDIEventTypes.NOTE_ON) return true;
                        
                        int noteCount = 0;
                        if (notesPlayed.TryGetValue(post.byOnOffNote, out noteCount))
                        {
                            if (noteCount > 0)
                            {
                                notesPlayed[post.byOnOffNote] -= 1;
                                if (post.uOffset > sequence.EndSample) // move up any stop events to end on the endsample
                                    post.uOffset = sequence.EndSample > curTime ? sequence.EndSample : 0; // if we missed the beat just remove it asap
                                return false;
                            }
                        }
                        
                        return true;
                    });
                }

                // remove all negative offsets (we can just flow back over the top) or things we've already scheduled
                midiPostList.RemoveAll(post => post.uOffset < curTime || post.uOffset <= prevScheduledUpTo); // TODO: test to see how many notes we're losing to this system by checking the cull rate of negative offsets?
                if (midiPostList.Count <= 0)
                {
                    sequence.State = BaScheduledMIDISequence.SequenceState.Finished;
                    continue;
                }

                // don't want to schedule too far ahead in the future
                midiPostList.RemoveAll(post => post.uOffset > _scheduledUpTo);
                
                if (midiPostList.Count > 0)
                {
                    AkMIDIPostArray midiPostArrayBuffer = BaMIDISequence.ConvertListToArray(midiPostList);

#if false
                    {
                        List<AkMIDIPost> list = midiPostList.FindAll(post => post.byType == AkMIDIEventTypes.NOTE_ON);
                        Debug.Log(
                            $"{sequence.AkComponent} posted {list.Count} NOTE ON and {midiPostList.Count - list.Count} NOTE OFF midi events on {sequence.AkEvent}");
                    }
#endif
                    
                    if (sequence.AkComponent != null)
                    {
                        var gameObjectID = AkUnitySoundEngine.GetAkGameObjectID(sequence.AkComponent);
                        AkUnitySoundEngine.PreGameObjectAPICall(sequence.AkComponent,
                            gameObjectID); // we should fix this to something faster but I think it might be fine (only runs once per gameobject)
                        
                        sequence.AkPlayingID = AkUnitySoundEngine.PostMIDIOnEvent(sequence.AkEvent.Id, gameObjectID,
                            midiPostArrayBuffer, (ushort)midiPostArrayBuffer.Count(), true,
                            (uint)AkCallbackType.AK_EnableGetSourcePlayPosition, null, null, sequence.AkPlayingID);
                        
                        sequence.OnNotesPosted?.Invoke(sequence, midiPostList);
                        sequence.PostedOns.AddRange(midiPostList.FindAll(post => post.byType == AkMIDIEventTypes.NOTE_ON));
                        sequence.PostedOffs.AddRange(midiPostList.FindAll(post => post.byType == AkMIDIEventTypes.NOTE_OFF));
                    }
                }
            }
            
            _scheduledSequences.RemoveAll(delegate(BaScheduledMIDISequence sequence)
            {
                if (sequence.State == BaScheduledMIDISequence.SequenceState.Finished)
                {
                    int[] notes = new int[256];
                    List<byte> onNotes = new List<byte>();
                    List<byte> offNotes = new List<byte>();
                    List<ulong> timings = new List<ulong>();
                    foreach (var midiPost in sequence.PostedOns)
                    {
                        notes[midiPost.byOnOffNote] += 1;
                        onNotes.Add(midiPost.byOnOffNote);
                        timings.Add(midiPost.uOffset);
                    }
                    foreach (var midiPost in sequence.PostedOffs)
                    {
                        notes[midiPost.byOnOffNote] -= 1;
                        offNotes.Add(midiPost.byOnOffNote);
                    }

                    List<AkMIDIPost> stopEvents = new List<AkMIDIPost>();
                    bool needsStop = false;
                    for (int i = 0; i < 128; ++i)
                    {
                        if (notes[i] > 0)
                        {
                            if (sequence.AkComponent != null)
                            {
                                needsStop = true;
                                for (int j = 0; j < notes[i]; ++j)
                                {
                                    stopEvents.Add(new AkMIDIPost
                                    {
                                        byOnOffNote = (byte)i,
                                        byType = AkMIDIEventTypes.NOTE_OFF,
                                        uOffset = 0
                                    });
                                }
                            }
                        }
                    }

                    if (needsStop)
                    {
                        var midiPostArrayBuffer = BaMIDISequence.ConvertListToArray(stopEvents);
                        var gameObjectID = AkUnitySoundEngine.GetAkGameObjectID(sequence.AkComponent);
                        /*
                        AkUnitySoundEngine.PostMIDIOnEvent(sequence.AkEvent.Id, gameObjectID,
                            midiPostArrayBuffer, (ushort)midiPostArrayBuffer.Count(), false,
                            (uint)AkCallbackType.AK_EnableGetSourcePlayPosition, null, null, sequence.AkPlayingID);
                            */
                        
                        AkUnitySoundEngine.StopMIDIOnEvent(sequence.AkEvent.Id, sequence.AkComponent, sequence.AkPlayingID);
                        
#if UNITY_EDITOR   
                        List<short> scaleDegrees = new List<short>();
                        foreach (var note in sequence.MIDISequence.Events)
                        {
                            scaleDegrees.Add(note.ScaleDegree);
                        }
                        Debug.LogWarning("Possibly have a neverending note on gameobject: " +
                                         sequence.AkComponent.name + " on event " + sequence.AkEvent.Name +
                                         "\nSequence: " + string.Join(" ", scaleDegrees) + "\nOns: " +
                                         string.Join(" ", onNotes) + "\nOffs: " + string.Join(" ", offNotes));
#endif
                    }
                    
                    if (onNotes.Count > sequence.MIDISequence.GetNoteCount())
                    {
                        Debug.LogWarning("Posting extra notes on " + sequence.AkComponent.name +
                                         " on event " + sequence.AkEvent.Name + "\nTimings: " + string.Join(" ", timings));
                    }
                    
                    
                    // sequence must exist because we scheduled it (except for sing because angry soudns)_
                    if (sequence.MotifType != BaAudibleSoundType.Sing)
                    {
                        _playingSequencesByEvent[sequence.AkEvent] -= 1;
                    }

                    sequence.OnSequenceFinished?.Invoke(sequence);
                    return true;
                }
                
                return false;
            });

            _oldestScheduledSample = oldestSampleThisFrame;
        }

        private ulong GetOldestRelevantGrid()
        {
            ulong oldest = ulong.MaxValue;
            // go through all clocks and find the oldest grid
            foreach (var clock in _midiClocks)
            {
                foreach (var gridIndex in clock.GetAllActiveGrids())
                {
                    clock.CalculateNextGrid(gridIndex); // update the grid so prevGrid is up to date
                    oldest = Math.Min(oldest,clock.GetPrevGridBeat(gridIndex));
                }
                
            }
            return oldest;
        }

        public void PostOnNextBeat(GameObject akComponent, AK.Wwise.Event akEvent, short scaleDegree = 0, BaMIDIMoment midiMoment = new BaMIDIMoment(), double length = 1.0)
        {
            PostMidiSequence(akComponent, akEvent, new BaMIDISequence(scaleDegree, length), midiMoment);
        }

        public int PostMidiSequence(GameObject akComponent, AK.Wwise.Event akEvent, BaMIDISequence sequence, BaMIDIMoment midiMoment = new BaMIDIMoment(), BaAudibleSoundType soundType = BaAudibleSoundType.Empty)
        {
            var scheduled = new BaScheduledMIDISequence(akComponent, akEvent, sequence,0, midiMoment, soundType);
            return PostMidiSequence(scheduled);
        }

        // wow this function got fat
        public int PostMidiSequence(BaScheduledMIDISequence scheduledMIDISequence)
        {
            float maxPlaybackDist = _maxPlaybackOverrides.GetDistanceLimit(scheduledMIDISequence.AkEvent);
            // check range and playback count
            if (scheduledMIDISequence.MotifType != BaAudibleSoundType.Empty &&
                (scheduledMIDISequence.AkComponent.transform.position - Camera.main.transform.position).sqrMagnitude >
                maxPlaybackDist * maxPlaybackDist)
            {
                return -1;
            }


            if (_playingSequencesByEvent.ContainsKey(scheduledMIDISequence.AkEvent))
            {
                if (_playingSequencesByEvent[scheduledMIDISequence.AkEvent] > _maxPlaybackOverrides.GetVoiceLimit(scheduledMIDISequence.AkEvent) && !scheduledMIDISequence.AkComponent.CompareTag("Player"))
                {
                    return -1;
                    /*
                    for (int i = 0; i < _scheduledSequences.Count; i++)
                    {
                        if (_scheduledSequences[i].AkEvent == scheduledMIDISequence.AkEvent)
                        {
                            StopMIDISequence(_scheduledSequences[i].ID,
                                _scheduledSequences[i].MIDIMoment.GetMIDIClock().CalculateNextBeat());
                            break;
                        }
                    }
                    */
                }

                _playingSequencesByEvent[scheduledMIDISequence.AkEvent] += 1;
            }
            else
            {
                _playingSequencesByEvent.Add(scheduledMIDISequence.AkEvent, 1);
            }
            

            // add sequence to queue
            OnMIDIScheduled?.Invoke(scheduledMIDISequence);
            _scheduledSequences.Add(scheduledMIDISequence);
            return scheduledMIDISequence.ID;
        }

        // not thread safe and a problem bc of it
        // End sample is when the currently playing notes will stop
        public void StopMIDISequence(int playingID, ulong endSample = ulong.MaxValue)
        {
            var sequence = GetMIDISequence(playingID);
            if (sequence != null)
            {
                StopMIDISequence(sequence,endSample);
            }
        }

        public void StopMIDISequence(GameObject akComponent, AK.Wwise.Event akEvent, ulong endSample = ulong.MaxValue)
        {
            foreach (var sequence in _scheduledSequences)
            {
                if (sequence.AkComponent == akComponent && sequence.AkEvent == akEvent)
                {
                    StopMIDISequence(sequence,endSample);
                }
            }
        }

        private void StopMIDISequence(BaScheduledMIDISequence sequence, ulong endSample = ulong.MaxValue)
        {
            sequence.State = BaScheduledMIDISequence.SequenceState.Stopping;
            sequence.StoppedSample = sequence.ScheduledUpToSample;
            sequence.EndSample = endSample;
        }

        public BaScheduledMIDISequence GetMIDISequence(int playingID)
        {
            return _scheduledSequences.Find(sequence => sequence.ID == playingID);
        }

        public List<BaScheduledMIDISequence> GetScheduledMIDISequences()
        {
            return _scheduledSequences;
        }

        public BaMIDIClock GetMIDIClock(BaClockIndex index = BaClockIndex.Default)
        {
            int i = (int)index;
            if (_midiClocks.Count > i)
            {
                return _midiClocks[i];
            }
            Debug.LogError("Invalid MIDIClock index.");
            return null;
        }

        public List<BaMIDIClock> GetMIDIClocks()
        {
            return _midiClocks;
        }
        
        public uint GetSampleRate()
        {
            return _sampleRate;
        }
        
        public uint GetSamplesPerBuffer()
        {
            return _samplesPerBuffer;
        }

        public ulong GetScheduleUpToSample()
        {
            return _scheduledUpTo;
        }

        public ulong GetOldestScheduledSample()
        {
            return _oldestScheduledSample;
        }
        
        public float GetSecondsToSample(ulong sample)
        {
            ulong curTime = AkUnitySoundEngine.GetSampleTick();
            bool inPast = curTime > sample;
            ulong samplesToStart = inPast ? curTime - sample : sample - curTime;
            return (inPast ? -1 : 1) * (float)samplesToStart / _sampleRate;
        }
    }
}
