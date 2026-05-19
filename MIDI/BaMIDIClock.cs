using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Baacadia.GameLogic.Runtime.Audio.MIDI
{
    public class BaTempoChange
    {
        public ulong SampleStart;
        public ulong SampleEnd;
        public long RateOfChangeInSamples;
        public double BeatLength;
        public ulong StartTempoInSamples;
        public ulong EndTempoInSamples;
        public double StartTempo;
        public double EndTempo;

        public BaTempoChange(ulong start, double startTempo, double goalTempo, double length)
        {
            double samplesPerMinute = (BaMIDIScheduler.Ins.GetSampleRate() * 60.0f);
            
            SampleStart = start;
            StartTempo = startTempo;
            EndTempo = goalTempo;
            StartTempoInSamples = (ulong)(samplesPerMinute / startTempo);
            EndTempoInSamples = (ulong)(samplesPerMinute / goalTempo);
            BeatLength = length;
            RateOfChangeInSamples = (((long)EndTempoInSamples - (long)StartTempoInSamples) / (long)length);
            // evaluate sample value
            SampleEnd = (ulong)(0.5 * RateOfChangeInSamples * length * length + StartTempoInSamples * length + SampleStart);
        }

        public double CalculateBeatOffsetFromStart(ulong sample)
        {
            // all this code only works for accel rn
            if (SampleStart >= sample)
                return 0.0;
            
            // b^2 - 4ac but distributed negative for better math
            double determinant = (StartTempoInSamples * StartTempoInSamples) + 2.0 * RateOfChangeInSamples * (sample - SampleStart);
            
            if(determinant < 0)
                return Double.MinValue;

            // get the larger value
            double sqrtDeterminant = Math.Sqrt(determinant);
            double t0 = (-1.0 * StartTempoInSamples + sqrtDeterminant) / (1.0 * RateOfChangeInSamples);
            double t1 = (-1.0 * StartTempoInSamples - sqrtDeterminant) / (1.0 * RateOfChangeInSamples);

            return RateOfChangeInSamples > 0 ? Math.Max(t0,t1) : Math.Min(t0,t1);
        } 

        public ulong CalculateSampleOfBeatFromStartOfChange(double beat)
        {
            return (ulong)(0.5 * RateOfChangeInSamples * beat * beat + StartTempoInSamples * beat + SampleStart);
        }

        public double CalculateTempoAtSample(ulong sample)
        {
            if (sample >= SampleEnd)
            {
                return EndTempo;
            }

            double beatsFromStart = CalculateBeatOffsetFromStart(sample);
            return StartTempo + (EndTempo - StartTempo) * (beatsFromStart / BeatLength);
        }
    }
    
    public class BaMIDIClock
    {
        [SerializeField] private double _startTempo = 54.0f;
        private ulong _samplesPerBeat;
        private ulong _nextBeat = 0;
        private ulong _prevBeat = 0;
        private readonly uint _sampleRate;
        private readonly uint _samplesPerBuffer;
        private readonly Dictionary<int,uint> _beatsPerGrid;
        private readonly Dictionary<int,ulong> _nextGrid;
        private readonly Dictionary<int,ulong> _prevGrid;
        private int _usedGridIds = 0;
        private readonly List<BaTempoChange> _tempoChanges;
        private readonly List<BaTempoChange> _completedTempoChanges;
        

        public BaMIDIClock()
        {
            _sampleRate = BaMIDIScheduler.Ins.GetSampleRate();
            _samplesPerBuffer = BaMIDIScheduler.Ins.GetSamplesPerBuffer();
            _beatsPerGrid = new Dictionary<int, uint>();
            _nextGrid = new Dictionary<int, ulong>();
            _prevGrid = new Dictionary<int, ulong>();
            _tempoChanges = new List<BaTempoChange>();
            _completedTempoChanges = new List<BaTempoChange>();
            SetStartingTempo(_startTempo);
        }

        public ulong CalculateNextBeat()
        {
            ulong curSample = AkUnitySoundEngine.GetSampleTick();
            if (_nextBeat > curSample + _samplesPerBuffer)
            {
                return _nextBeat; // if we haven't rendered the already rendered the next beat use that
            }

            int count = 0;
            // find the next beat in samples (that is in the next frame)
            while (_nextBeat < curSample + _samplesPerBuffer)
            {
                count++;
                ulong temp = GetSampleTimeOfBeat(_nextBeat, 1.0);
                if (temp <= _nextBeat || count > 1000)
                {
                    Debug.LogError("CalculateNextBeat failed to find a next beat");
                    break;
                }

                _prevBeat = _nextBeat; // keep track of the last beat
                _nextBeat = temp;
            }

            return _nextBeat;
        }

        public ulong CalculateNextFraction(ulong fraction)
        {
            // this one is going to be tough to get to work with the tempo changes (or not I have an idea go back one beat then go back forward?)
            double f = (1.0 / fraction);
            CalculateNextBeat(); // force calculate next beat so prevbeat is up to date
            ulong prevBeat =  _prevBeat;
            ulong curTime = AkUnitySoundEngine.GetSampleTick();
            while (prevBeat < curTime + _samplesPerBuffer)
            {
                prevBeat = GetSampleTimeOfBeat(prevBeat,f);
            }
            return prevBeat;
        }

        public ulong CalculateNextGrid(int gridIndex)
        {
            if (!_nextGrid.ContainsKey(gridIndex))
            {
                Debug.LogError("Invalid grid index");
                return 0;
            }
            
            ulong curSample = AkUnitySoundEngine.GetSampleTick();
            if (_nextGrid[gridIndex] > curSample + _samplesPerBuffer)
            {
                return _nextGrid[gridIndex]; // if we haven't rendered the already rendered the next beat use that
            }

            // find the next beat in samples (that is in the next frame)
            while (_nextGrid[gridIndex] < curSample + _samplesPerBuffer)
            {
                _prevGrid[gridIndex] = _nextGrid[gridIndex];
                _nextGrid[gridIndex] = GetSampleTimeOfBeat(_nextGrid[gridIndex], _beatsPerGrid[gridIndex]);
            }

            return _nextGrid[gridIndex];
        }

        public ulong CalculateSampleOffsetToNextBeat()
        {
            ulong nextBeat = CalculateNextBeat();
            ulong curTime = AkUnitySoundEngine.GetSampleTick();
            return nextBeat - curTime;
        }
        
        public ulong CalculateSampleOffsetToNextFraction(ulong fraction)
        {
            ulong nextBeat = CalculateNextFraction(fraction);
            ulong curTime = AkUnitySoundEngine.GetSampleTick();
            return nextBeat - curTime;
        }

        public ulong CalculateSampleOffsetToNextGrid(int gridIndex)
        {
            ulong nextGrid = CalculateNextGrid(gridIndex);
            ulong curTime = AkUnitySoundEngine.GetSampleTick();
            return nextGrid - curTime;
        }

        // ground truth function for calculating the time of a beat offset from a sample
        public ulong GetSampleTimeOfBeat(ulong sampleStart, double beat)
        {
            // if no tempochanges default to normal tempo
            if (_tempoChanges.Count < 1)
            { 
                return sampleStart + (ulong)(GetSamplesPerBeat() * beat);
            }
            // remove completed tempo changes
            if (_completedTempoChanges.Count > 0)
            {
                foreach (var completedTempo in _completedTempoChanges)
                {
                    _tempoChanges.Remove(completedTempo);
                }
                _completedTempoChanges.Clear();
            }

            // iterate through the tempo changes list and find the relevant changes and apply them
            ulong nextBeat = sampleStart;
            double beatsRemaining = beat;
            
            // tempo changes are always in order of start and end time (tempo changes cannot overlap)
            for (int i = 0; i < _tempoChanges.Count; ++i)
            {
                BaTempoChange tempoChange = _tempoChanges[i];
                // first see if we've entered this tempo change if not calculate up to that point
                if (nextBeat <= tempoChange.SampleStart)
                {
                    ulong samplesUntilTempoChange = tempoChange.SampleStart - nextBeat;
                    double beatsUntilTempoChange = samplesUntilTempoChange / (double)tempoChange.StartTempoInSamples;

                    if (beatsUntilTempoChange >= beatsRemaining)
                    {
                        return nextBeat + (ulong)(tempoChange.StartTempoInSamples * beatsRemaining); // easy out on the linear option
                    }
                    else
                    {
                        beatsRemaining -= beatsUntilTempoChange;
                        nextBeat = tempoChange.SampleStart;
                    }
                }
                
                // then see if the beat is contained within the tempo change
                if (nextBeat < tempoChange.SampleEnd)
                {
                    double nextBeatOffsetFromTempoChange = tempoChange.CalculateBeatOffsetFromStart(nextBeat);
                    double beatsLeftInTempoChange = tempoChange.BeatLength - nextBeatOffsetFromTempoChange;
                    if (beatsRemaining >= beatsLeftInTempoChange)
                    {
                        nextBeat = tempoChange.SampleEnd;
                        beatsRemaining -= beatsLeftInTempoChange;
                    }
                    else
                    {
                        return tempoChange.CalculateSampleOfBeatFromStartOfChange(nextBeatOffsetFromTempoChange +
                            beatsRemaining);
                    }
                }
                // if nextBeat >- tempoChange.SampleEnd we don't care about this tempoChange go next but mark this one for delete (only if we've actually passed it and it's not the only remaining)
                if (i < _tempoChanges.Count - 1 && BaMIDIScheduler.Ins.GetOldestScheduledSample() > tempoChange.SampleEnd)
                {
                    _completedTempoChanges.Add(tempoChange);
                }
            }
            
            // after going through every tempo change if there's still beats remaining
            return nextBeat + (ulong)(_tempoChanges[^1].EndTempoInSamples * beatsRemaining);
        }
        
        public ulong GetSampleTimeOfBeat(BaMIDIMoment midiMoment, double beat)
        {
            return GetSampleTimeOfBeat(midiMoment.GetSampleAtStart(),beat);
        }

        // calls the ground truth function
        public ulong GetSampleOffsetOfBeat(ulong sampleStart, double beat)
        {
            ulong curTime = AkUnitySoundEngine.GetSampleTick();
            return GetSampleTimeOfBeat(sampleStart, beat) - curTime;
        }
        
        public ulong GetSampleOffsetOfBeat(BaMIDIMoment midiMoment, double beat)
        {
            return GetSampleOffsetOfBeat(midiMoment.GetSampleAtStart(), beat);
        }

        public ulong GetFirstBeatOutsideScheduled()
        {
            // might need to push this further into the future to not cause issues with the scheduling look ahead rate
            ulong startSample = CalculateNextBeat();

            while (startSample < BaMIDIScheduler.Ins.GetScheduleUpToSample())
            {
                startSample = GetSampleTimeOfBeat(startSample, 1);
            }

            return startSample;
        }

        public void AddTempoChange(double targetTempo, double length)
        {
            ulong startSample = GetFirstBeatOutsideScheduled();
            
            double tempo = _startTempo;
            if (_tempoChanges.Count > 0)
            {
                BaTempoChange lastChange = _tempoChanges[^1];
                if (lastChange.SampleEnd > startSample)
                {
                    // get the ending tempo of the tempo change we're stopping
                    tempo = lastChange.CalculateTempoAtSample(startSample);
                    lastChange.BeatLength = lastChange.CalculateBeatOffsetFromStart(startSample);
                    lastChange.SampleEnd = startSample;
                    lastChange.EndTempo = tempo;
                }
                else
                {
                    tempo = lastChange.EndTempo;
                }
            }
            
            if (Math.Abs(targetTempo - tempo) > 1.0)
            {
                _tempoChanges.Add(new BaTempoChange(startSample, tempo, targetTempo, length));
            }
            else
            {
                //Debug.LogWarning("Tried to start a tempo change with no tempo delta");
            }
        }

        public List<BaTempoChange> GetTempoChanges()
        {
            return _tempoChanges;
        }

        public void SetStartingTempo(double newTempo)
        {
            _startTempo = newTempo;
            _samplesPerBeat = (ulong)((_sampleRate * 60.0) / _startTempo);
        }

        public double GetStartingTempo()
        {
            return _startTempo;
        }

        public ulong GetSamplesPerBeat()
        {
            return _samplesPerBeat;
        }

        public int StartGridOnNextBeat(uint beatsPerGrid)
        {
            int gridId = ++_usedGridIds;
            _beatsPerGrid.Add(gridId,beatsPerGrid);
            _nextGrid.Add(gridId,CalculateNextBeat());
            _prevGrid.Add(gridId,CalculateNextBeat());
            return gridId;
        }
        
        public void StopGrid(int gridIndex)
        {
            _beatsPerGrid.Remove(gridIndex);
            _nextGrid.Remove(gridIndex);
        }

        public ulong GetPrevGridBeat(int gridIndex)
        {
            return _prevGrid[gridIndex];
        }

        public ulong GetGridLength(int gridIndex)
        {
            return _beatsPerGrid[gridIndex];
        }

        public List<int> GetAllActiveGrids()
        {
            return _nextGrid.Keys.ToList();
        }
}
}
