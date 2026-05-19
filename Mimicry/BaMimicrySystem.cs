using System;
using System.Collections.Generic;
using Baacadia.GameLogic.Runtime.Audio.MIDI;
using Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations;
using Baacadia.GameLogic.Runtime.Effects;
using GameLogic.Runtime.Audio.Mimicry;
using GameLogic.Runtime.Effects;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

namespace Baacadia.GameLogic.Runtime.Audio.Mimicry
{
    public class BaMimicrySystem : MonoBehaviour
    {
        public static BaMimicrySystem Ins = null;
        private readonly List<BaScheduledMIDISequence> _heardMotifs  = new();
        [SerializeField] private float motifMemoryLength = 45.0f;
        [SerializeField] private double goalMotifSpacing = 4.0;
        [FormerlySerializedAs("_soundTypeDatabase")] [SerializeField] private BaAudibleSoundTypeDatabase soundTypeDatabase;
        public static event BaScheduledMIDIDelegate OnMotifScheduled;
        
        private readonly Dictionary<BaAudibleSoundType,BaAudibleSoundTypeData> _activeSounds = new();
        private readonly Dictionary<GameObject, NoteVFXEmitter> _registeredGameObjects = new();
        private int _singIndex = 0;
        private BaMIDISequence _singMotif;

        private void Awake()
        {
            if (Ins == null)
            {
                Ins = this;
                if (soundTypeDatabase != null)
                {
                    // load dictionary for easy lookup
                    foreach (var entry in soundTypeDatabase._soundTypesData)
                    {
                        _activeSounds[entry.audibleSoundType] = entry;
                    }
                }
                // save specific sing sequence for BACADA motion
                _singMotif = BaMimicrySystem.Ins.GetMotifDefinition(BaAudibleSoundType.Sing).GetStartSequence(1);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        // convert to Audible Sound Type
        public int PostRecordableSoundMotif(GameObject akComponent, SoundType soundType,
            BaMIDIMoment midiMoment = new BaMIDIMoment())
        {
            BaAudibleSoundType audibleSoundType = BaRecordableSoundSystem.Instance.GetAudibleSoundType(soundType);
            if (audibleSoundType == BaAudibleSoundType.Empty)
            {
                Debug.LogError($"GlobalSoundConfig does not have audible soundtype for gameplay soundtype {soundType}");
                return -1;
            }
            
            return PostRecordableSoundMotif(akComponent, audibleSoundType, midiMoment);
        }

        // time selection
        public int PostRecordableSoundMotif(GameObject akComponent, BaAudibleSoundType soundType,
            BaMIDIMoment midiMoment = new BaMIDIMoment())
        {
            BaMotifDefinition motifDefinition = GetMotifDefinition(soundType);
            double offset = 0.0;
                
            
            BaScheduledMIDISequence prevSequenceSharedType = FindPreviousSequence(soundType);
            if (prevSequenceSharedType != null)
            {
                // calculate start sample with goal offset
                ulong goalSampleStart = prevSequenceSharedType.MIDIMoment.GetMIDIClock()
                    .GetSampleTimeOfBeat(prevSequenceSharedType.StartSample, goalMotifSpacing);
                // ensure start sample is valid
                if (midiMoment.GetSampleAtStart() < goalSampleStart)
                {
                    offset = goalMotifSpacing;
                }
            }
            
            return PostRecordableSoundMotif(akComponent, soundType, midiMoment, offset);
        }
        
        // soundtype injection into sequence selection
        public int PostRecordableSoundMotif(GameObject akComponent, SoundType soundType, BaMIDIMoment midiMoment, double offset)
        {
            BaAudibleSoundType audibleSoundType = BaRecordableSoundSystem.Instance.GetAudibleSoundType(soundType);
            if (audibleSoundType == BaAudibleSoundType.Empty)
            {
                Debug.LogError($"GlobalSoundConfig does not have audible soundtype for gameplay soundtype {soundType}");
                return -1;
            }
            return PostRecordableSoundMotif(akComponent, audibleSoundType, midiMoment, offset);
        }
        
        // sequence selection
        public int PostRecordableSoundMotif(GameObject akComponent, BaAudibleSoundType soundType, BaMIDIMoment midiMoment, double offset)
        {
            BaMotifDefinition motifDefinition = GetMotifDefinition(soundType);
            var sequence = motifDefinition.GetStartSequence();
            return PostRecordableSoundMotif(akComponent, soundType, sequence, midiMoment, offset);
        }

        // select scale degree and apply transformations
        public int PostRecordableSoundMotif(GameObject akComponent, BaAudibleSoundType soundType, BaMIDISequence sequence, BaMIDIMoment midiMoment, double offset)
        {
            BaAudibleSoundTypeData motifData = GetAudibleSoundTypeData(soundType);
            if (motifData == null)
            {
                Debug.LogError($"GlobalSoundConfig does not have a definition for soundtype {soundType}");
                return -1;
            }
            
            var akEvent = motifData.akEvent;
            short startingDegree = 0; // scale degree offset from base sequence
            short baacDegree = 0; // target degree sequence is representing from sing sequence

            // calculate starting degree to shift root note to follow BACADA motif
            if (soundType != BaAudibleSoundType.Sing && soundType != BaAudibleSoundType.RecordableSuccess)
            {
                short targetDegree = 0;
                bool shouldMoveToNextNote = true;
                SortHeardSequences();
                if (_heardMotifs.Count > 0)
                {
                    BaScheduledMIDISequence prevSequence = _heardMotifs[^1];
                    BaMIDIClock midiClock = midiMoment.GetMIDIClock();
                    if (midiClock.GetSampleTimeOfBeat(prevSequence.StartSample,prevSequence.BeatOffset) == midiClock.GetSampleTimeOfBeat(midiMoment.GetSampleAtStart(),offset))
                    {
                        shouldMoveToNextNote = false;
                        baacDegree = prevSequence.BaacDegree;
                    }
                }
                
                if(shouldMoveToNextNote)
                {
                    // if there's no sequences use the current index and move to the next root note
                    baacDegree = _singMotif.GetAbsoluteNote(_singIndex);
                    targetDegree = baacDegree;
                    _singIndex = (_singIndex + 1) % _singMotif.Events.Length;
                }
                else
                {
                    // if the previous sequence begins at the same time, instead offset by a P4
                    targetDegree = (short)(baacDegree + Random.Range(-1, 2) * 3);
                }
                
                var lowestNote = sequence.GetNoteRange().Min;
                startingDegree = (short)BaScale.Modulo(targetDegree - lowestNote, 7);
            }
            
            // apply soundtype specific transformations
            BaScheduledMIDISequence other = FindPreviousSequence(soundType);
            TranslateMotif(ref sequence, other?.MIDISequence ?? default, motifData.GetTransformations());
            // apply noise transformations
            if (soundType != BaAudibleSoundType.Sing && soundType != BaAudibleSoundType.RecordableSuccess)
            {
                ApplyNoise(ref sequence);
            }

            BaScheduledMIDISequence scheduledMIDISequence =
                new BaScheduledMIDISequence(akComponent, akEvent, sequence, startingDegree, midiMoment, soundType);
            scheduledMIDISequence.BeatOffset += offset;
            scheduledMIDISequence.BaacDegree = baacDegree;
            

            return PostRecordableSoundMotif(scheduledMIDISequence);
        }

        // register motif in all systems
        public int PostRecordableSoundMotif(BaScheduledMIDISequence scheduledMIDISequence)
        {
            // actually schedule the motif for playback
            int playingID = BaMIDIScheduler.Ins.PostMidiSequence(scheduledMIDISequence);
            if (playingID != BaScheduledMIDISequence.INVALID_ID)
            {
                // track motifs that successfully schedule
                _heardMotifs.Add(scheduledMIDISequence);
                OnMotifScheduled?.Invoke(scheduledMIDISequence);

                // connect note vfx
                if (!_registeredGameObjects.TryGetValue(scheduledMIDISequence.AkComponent, out var noteVFXEmitter))
                {
                    GameObject noteVFX = Instantiate(BaRecordableSoundSystem.Instance.globalSoundConfig.notesEffectPrefab,
                        scheduledMIDISequence.AkComponent.transform);
                    noteVFXEmitter = noteVFX.GetComponent<NoteVFXEmitter>();
                    _registeredGameObjects.Add(scheduledMIDISequence.AkComponent,noteVFXEmitter);
                }
                noteVFXEmitter.RegisterVFX(ref scheduledMIDISequence.OnNotesPosted);
            }
            

            return playingID;
        }

        void TranslateMotif(ref BaMIDISequence sequence, BaMIDISequence other,
            List<BaMIDITransformDefinition> transformDefinitions)
        {
            foreach (var transformDef in transformDefinitions)
            {
                transformDef.Transform(ref sequence, other);
            }
        }

        void ApplyNoise(ref BaMIDISequence sequence)
        {
            // noise soundtype should always exist and stores noise transformations
            var noiseTransforms = GetAudibleSoundTypeData(BaAudibleSoundType.Noise).GetTransformations();
            BaMIDISequence other = default;
            float noiseLevel  = NoiseEffectManager.GetNoiseValue();
            
            foreach (var transformDef in noiseTransforms)
            {
                if (Random.Range(0.0f, 100.0f) < noiseLevel)
                {
                    transformDef.Transform(ref sequence, other);
                }
            }
        }

        BaScheduledMIDISequence FindPreviousSequence(BaAudibleSoundType soundType)
        {
            SortHeardSequences();
            int index = _heardMotifs.Count-1;
            while (index >= 0)
            {
                if (_heardMotifs[index].MotifType == soundType)
                {
                    return _heardMotifs[index];
                }
                index--;
            }

            return null;
        }

        private void SortHeardSequences()
        {
            BaMIDIClock clock = BaMIDIScheduler.Ins.GetMIDIClock();
            // clear sequences from a while ago
            _heardMotifs.RemoveAll((sequence) => sequence.StartSample < BaMIDIScheduler.Ins.GetOldestScheduledSample() - (BaMIDIScheduler.Ins.GetSampleRate() * motifMemoryLength));
            // sort based off actual sample start
            _heardMotifs.Sort((sequence1, sequence2) => clock.GetSampleTimeOfBeat(sequence1.StartSample,sequence1.BeatOffset).CompareTo(clock.GetSampleTimeOfBeat(sequence2.StartSample,sequence2.BeatOffset)));
        }
        
        public AK.Wwise.Event GetAkEvent(BaAudibleSoundType soundType)
        {
            BaAudibleSoundTypeData data = GetAudibleSoundTypeData(soundType);
            if (data != null)
            {
                return data.akEvent;
            }
            Debug.LogWarning($"Event for SoundType {soundType} not found.");
            return null;
        }
        
        public BaMotifDefinition GetMotifDefinition(BaAudibleSoundType soundType)
        {
            BaAudibleSoundTypeData data = GetAudibleSoundTypeData(soundType);
            if (data != null)
            {
                return data.motifDefinition;
            }
            Debug.LogWarning($"Motif for SoundType {soundType} not found.");
            return null;
        }

        public BaAudibleSoundTypeData GetAudibleSoundTypeData(BaAudibleSoundType soundType)
        {
            if (_activeSounds.TryGetValue(soundType, out var data))
            {
                return data;
            }
            Debug.LogWarning($"Data for SoundType {soundType} not found.");
            return null;
        }
    }
}
