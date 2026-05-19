using System;
using System.Collections;
using System.Collections.Generic;
using Baacadia.GameLogic.Runtime.Audio.MIDI;
using Baacadia.GameLogic.Runtime.Audio.MIDI.Transformations;
using Baacadia.GameLogic.Runtime.Audio.Mimicry;
using GameLogic.Runtime.Audio.MIDI.Transformations;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GameLogic.Runtime.Audio.Mimicry
{
    public enum SingVoiceType
    {
        Ostinato,
        Chords,
        Comping
    }
    
    
    public class BaSingManager : MonoBehaviour
    {
        public static BaSingManager Ins = null;
        
        private List<Tuple<BaScheduledMIDISequence,SingVoiceType>> _playingSequences = new List<Tuple<BaScheduledMIDISequence, SingVoiceType>>();
        private AK.Wwise.Event _singEvent;
        [SerializeField] private float lfoPeriod = 30.0f;

        [SerializeReference] private BaMIDIVelocityCurveTransformation _crescendoTransformation;
        [SerializeReference] private BaMIDIVelocityCurveTransformation _swellTransformation;

        private void Awake()
        {
            if (Ins == null)
            {
                Ins = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            var soundData = BaMimicrySystem.Ins.GetAudibleSoundTypeData(BaAudibleSoundType.Sing);
            _singEvent = soundData.akEvent;
        }

        // this function currently has to find a currently playing sing with no gameobject, in the future we won't need to as sing will just be pasued
        public int StartPlayingOnGameObject(GameObject inGameObject, SingVoiceType voiceType)
        {
            float lfo = (Mathf.Sin((1.1f * Time.time / lfoPeriod) * 2 * Mathf.PI) + Mathf.Sin((1.9f * Time.time / lfoPeriod) * 2 * Mathf.PI)) / 2.0f;
            short startingDegree = 0;
            
            BaScheduledMIDISequence prevSequenceSharedType = FindPreviousSequence(voiceType);
            BaScheduledMIDISequence prevSequenceSharedEmitter = FindPreviousSequence(inGameObject);
            BaMIDIMoment midiMoment = new BaMIDIMoment();
            BaMIDISequence singSequence = BaMimicrySystem.Ins.GetMotifDefinition(BaAudibleSoundType.Sing).GetStartSequence(1);
            if (prevSequenceSharedEmitter != null)
            {
                singSequence = prevSequenceSharedEmitter.MIDISequence;
                startingDegree = prevSequenceSharedEmitter.StartingDegree;
            }
            else
            {
                switch (voiceType)
                {
                    case SingVoiceType.Ostinato:
                        singSequence = BaMimicrySystem.Ins.GetMotifDefinition(BaAudibleSoundType.Sing)
                            .GetStartSequence(0);
                        BaMIDIVelocityScaleTransformation scaleUp = new BaMIDIVelocityScaleTransformation
                        {
                            chance = 1.0f,
                            scale = 2.0f
                        };
                        scaleUp.Transform(ref singSequence, new BaMIDISequence());
                        _crescendoTransformation.Transform(ref singSequence, new BaMIDISequence());
                        break;
                    case SingVoiceType.Chords:
                        singSequence = BaMimicrySystem.Ins.GetMotifDefinition(BaAudibleSoundType.Sing)
                            .GetStartSequence(2);
                        BaMIDITimeStretchTransformation timeStretchTransformation = new BaMIDITimeStretchTransformation
                        {
                            chance = 1.0f,
                            speed = 4 * Random.Range(1, 3)
                        };
                        timeStretchTransformation.Transform(ref singSequence, new BaMIDISequence());
                        _swellTransformation.Transform(ref singSequence, new BaMIDISequence());
                        break;
                    case SingVoiceType.Comping:
                        BaMIDITimeStretchTransformation compStretchTransformation = new BaMIDITimeStretchTransformation
                        {
                            chance = 1.0f,
                            speed = Mathf.Pow(2, Random.Range(0, 2))
                        };
                        BaMIDILastNoteExtenderTransformation lastNoteExtenderTransformation =
                            new BaMIDILastNoteExtenderTransformation
                            {
                                chance = 1.0f,
                                extraLength = 0.5
                            };
                        lastNoteExtenderTransformation.Transform(ref singSequence, new BaMIDISequence());
                        compStretchTransformation.Transform(ref singSequence, new BaMIDISequence());
                        midiMoment = new BaMIDIMoment(fraction: 2); // lock the bigger chords to proper beats
                        startingDegree = (short)(-7 * Random.Range(0, 2));
                        break;
                }
            }

            var scheduled = new BaScheduledMIDISequence(inGameObject, _singEvent, singSequence, startingDegree, midiMoment, BaAudibleSoundType.Sing);

            if (prevSequenceSharedType != null)
            {
                switch (voiceType)
                {
                    case SingVoiceType.Ostinato:
                        
                        ulong sampleOstinato = prevSequenceSharedType.MIDIMoment.GetMIDIClock().GetSampleTimeOfBeat(prevSequenceSharedType.StartSample, 8.0);
                        if (midiMoment.GetSampleAtStart() < sampleOstinato)
                        {
                            scheduled.StartSample = sampleOstinato;
                        }

                        break;
                    case SingVoiceType.Comping:
                        if (prevSequenceSharedEmitter != null)
                        {
                            if (prevSequenceSharedType.State == BaScheduledMIDISequence.SequenceState.Playing)
                            {
                                ulong sampleComp = prevSequenceSharedType.StartSample;
                                ulong endOfShared = prevSequenceSharedEmitter.MIDIMoment.GetMIDIClock()
                                    .GetSampleTimeOfBeat(prevSequenceSharedEmitter.StartSample,
                                        prevSequenceSharedEmitter.BeatOffset +
                                        prevSequenceSharedEmitter.MIDISequence.GetLengthInBeats() + 4);
                                ulong testStart = prevSequenceSharedType.MIDIMoment.GetMIDIClock()
                                    .GetSampleTimeOfBeat(sampleComp, 2.0);

                                
                                if (midiMoment.GetSampleAtStart() <= testStart)
                                {
                                    if (endOfShared > testStart)
                                    {
                                        scheduled.BeatOffset = 4.0 + Random.Range(0,5);
                                    }
                                    else
                                    {
                                        scheduled.StartSample = sampleComp;
                                        scheduled.BeatOffset = 2.0 + Random.Range(0,2);
                                    }
                                }
                            }
                            else
                            {
                                scheduled.BeatOffset = 0.5 * (int)(Mathf.Abs(lfo) * Random.Range(1.0f, 8.0f));
                            }
                        }
                        
                        break;
                }
            }
            
            
            int playingID = BaMimicrySystem.Ins.PostRecordableSoundMotif(scheduled);
            if (playingID != BaScheduledMIDISequence.INVALID_ID)
            {
                _playingSequences.Add(
                    new Tuple<BaScheduledMIDISequence, SingVoiceType>(scheduled, voiceType));
            }

            return playingID;
        }
        
        BaScheduledMIDISequence FindPreviousSequence(SingVoiceType voiceType)
        {
            int index = _playingSequences.Count-1;
            while (index >= 0)
            {
                if (_playingSequences[index].Item2 == voiceType)
                {
                    return _playingSequences[index].Item1;
                }
                index--;
            }

            return null;
        }
        
        BaScheduledMIDISequence FindPreviousSequence(GameObject gameObject)
        {
            int index = _playingSequences.Count-1;
            while (index >= 0)
            {
                if (_playingSequences[index].Item1.AkComponent == gameObject)
                {
                    return _playingSequences[index].Item1;
                }
                index--;
            }

            return null;
        }
    }
}
