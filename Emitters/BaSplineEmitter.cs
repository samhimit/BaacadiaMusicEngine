using Melanchall.DryWetMidi.Core;
using System.Collections.Generic;
using GameLogic.Runtime.Audio.Emitters;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace Baacadia.GameLogic.Runtime.Audio.Emitters
{
    public class BaSplineEmitter : BaEmitter
    {
        [SerializeField] private AK.Wwise.Event startStaticSplineEvent;
        [SerializeField] private AK.Wwise.Event startTravelSplineEvent;
        [SerializeField] private SplineContainer splineContainer;
       
        private AkPositionArray _positions;
        private AkPositionArray _positionsTravel;
        private GameObject _player;
        private GameObject travelDummy;
        private bool splineEventPlaying = true;
        private uint staticEventID = 0;
        private uint travelEventID = 0;

        [SerializeField] private float activationRange = 20f;

        [Header("Travel Emitters")]
        [SerializeField] private bool showDebug = false;
        [SerializeField] private bool useTravelEmitters = false;
        [SerializeField] private float travelEmitterSpeed = 0.1f;
        [SerializeField] private float travelEmitterSpacing = 0.5f;

        //New Spline Emitters
        private Dictionary<Spline, float[]> travelEmittersDict = new Dictionary<Spline, float[]>();


        // Start is called once before the first execution of Update after the MonoBehaviour is created
        public override void Start()
        {
            _player = GameObject.FindGameObjectWithTag("Player");

            base.Start();

            //Emitter Initialization handled by StartPlayback() function and baseclass start()
        }

        //BaEmitter Function Overrides
        protected override void StartPlayback()
        {
            //If using travel emitters, initialize AkPositionArray with 3 per spline
            int numEmitters = useTravelEmitters ? 3 : 1;

            _positions = new AkPositionArray((uint)(splineContainer.Splines.Count));
            _positionsTravel = new AkPositionArray((uint)(splineContainer.Splines.Count * numEmitters));

            //Set up travel emitters
            InitTravelEmitters();

            if (startStaticSplineEvent.IsValid())
            {
                staticEventID = startStaticSplineEvent.Post(gameObject);
            }

            splineEventPlaying = true;

            UpdateEmitterPositions(); // try to prevent popping
        }

        protected override void StopPlayback()
        {
            //Stop playing the WwiseEvent
            splineEventPlaying = false;

            if (staticEventID != 0)
            {
                AkUnitySoundEngine.StopPlayingID(staticEventID, 2000, AkCurveInterpolation.AkCurveInterpolation_Linear);
                staticEventID = 0;
            }

            //Check to stop travel emitter event
            if (useTravelEmitters && travelEventID != 0)
            {
                AkUnitySoundEngine.StopPlayingID(travelEventID, 2000, AkCurveInterpolation.AkCurveInterpolation_Linear);
                travelEventID = 0;
            }

            //Clean Up Arrays
            _positions.Reset();
            _positionsTravel.Reset();

            _positions.Dispose();
            _positionsTravel.Dispose();

        }

        // Update is called once per frame
        void Update()
        {
            // TODO: THIS SHOULD NOT BE ENABLE ON START BUT EMITTERENABLED OR ELSE THIS WILL ONLY RUN FOR AUTOACTIVATED EMITTERS
            if (bEmitterEnabled)
            {
                AdvanceTravelEmitter();
                UpdateEmitterPositions();
            }
        }

        void UpdateEmitterPositions()
        {
            //Null Checks
            if (!startStaticSplineEvent.IsValid()|| (useTravelEmitters && !startTravelSplineEvent.IsValid()))
            {
                return;
            }

            _positions.Reset();
            _positionsTravel.Reset();

            //Update position for player emitter
            foreach (var spline in splineContainer.Splines)
            {
                Vector3 playerPos = _player.transform.position;
                Vector3 playerPosLocal = splineContainer.transform.InverseTransformPoint(playerPos); // do everything in local space of the splines
                float3 nearestPoint;
                float nearestT;
                SplineUtility.GetNearestPoint(spline, playerPosLocal, out nearestPoint, out nearestT, SplineUtility.PickResolutionDefault,3);
                
                
                // hell is a place on earth
                Vector3 worldspaceLocation = splineContainer.transform.TransformPoint(nearestPoint);
                
                //Check if the player is in range of the spline 
                float distToSpline = Vector3.Distance(worldspaceLocation, playerPos);

                if (distToSpline > activationRange)
                {
                    continue;
                }

                _positions.Add(worldspaceLocation,Vector3.forward,Vector3.up);

                if (showDebug)
                {
                    Debug.DrawLine(playerPos, worldspaceLocation, Color.green, 0.1f, false);
                }
                

                //Update Positions for travel emitters
                if (useTravelEmitters && travelEmittersDict.TryGetValue(spline, out var tEmits))
                {
                    //Reset pos for each emitter per spline
                    foreach (float emitter in tEmits)
                    {
                        float3 localPos = spline.EvaluatePosition(emitter);
                        Vector3 worldPos = splineContainer.transform.TransformPoint(localPos);

                        _positionsTravel.Add(worldPos, Vector3.forward,Vector3.up);

                        if (showDebug)
                        {
                            Debug.DrawLine(playerPos, worldPos, Color.red, 0.1f, false);
                        }
                        
                    }
                }
            }

            //If no splines are in range and the event is not playing, return
            if(_positions.Count == 0 && !splineEventPlaying)
            {
                return;
            }

            //If no splines are in range, stop the wise event
            if (_positions.Count == 0 && splineEventPlaying)
            {
                splineEventPlaying = false;
                AkUnitySoundEngine.StopPlayingID(staticEventID, 2000, AkCurveInterpolation.AkCurveInterpolation_Linear);
                staticEventID = 0;

                //Check to stop travel emitter event
                if (useTravelEmitters)
                {
                    AkUnitySoundEngine.StopPlayingID(travelEventID, 2000, AkCurveInterpolation.AkCurveInterpolation_Linear);
                    travelEventID = 0;
                }

                return;
            }

            //If there are splines in range and the wwise is not playing, start the event
            if (!splineEventPlaying)
            {
                splineEventPlaying = true;
                staticEventID = startStaticSplineEvent.Post(gameObject);

                if (useTravelEmitters)
                {
                    travelEventID = startTravelSplineEvent.Post(travelDummy);
                }
            }

            AkUnitySoundEngine.SetMultiplePositions(gameObject, _positions, (ushort)_positions.Count, AkMultiPositionType.MultiPositionType_MultiSources);
            
            //Add travel emitter positions if applicable
            if (useTravelEmitters)
            {
                //Need to find a way to set multiple positions for different events
                //Maybe use a dummy child game object??
                AkUnitySoundEngine.SetMultiplePositions(travelDummy, _positionsTravel, (ushort)_positionsTravel.Count, AkMultiPositionType.MultiPositionType_MultiSources);
            }
        }

        void InitTravelEmitters()
        {
            travelEmittersDict.Clear();

            if (!useTravelEmitters) return;

            //Choose a random pos along the spline for the first travelEmitter to start
            float ePos1 = UnityEngine.Random.Range(0f, 1f);
            float ePos2 = Mathf.Repeat(ePos1 - travelEmitterSpacing, 1f);

            //For each spline, set position percentage of each emitter with spacing
            foreach (Spline spline in splineContainer.Splines)
            {
                travelEmittersDict[spline] = new float[] { ePos1, ePos2 };
            }

            //Post Travel Emitter Event
            if (startTravelSplineEvent.IsValid())
            {
                //Create travel emitter dummy gameObject
                travelDummy = new GameObject(this.name + "_TravelEmitter");
                travelDummy.transform.parent = transform;
                travelDummy.transform.position = transform.position;

                travelEventID = startTravelSplineEvent.Post(travelDummy);
            }
        }

        void AdvanceTravelEmitter()
        {
            if (!useTravelEmitters) return;

            float delta = travelEmitterSpeed * Time.deltaTime;

            foreach(var val  in travelEmittersDict.Values)
            {
                for (int i = 0; i < val.Length; i++)
                {
                    val[i] += delta;

                    //Wrap around if emitter reaches the end of the spline
                    if (val[i] >= 1f)
                    {
                        val[i] -= 1f;
                    }
                }
            }
        }
        
    }
}
