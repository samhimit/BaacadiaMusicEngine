using UnityEngine;

public class BaRoomAwareObjHelper : MonoBehaviour
{
    public GameObject BaRoomAwareObj;

    public void createRoomAwareObj()
    {
        //When this component is added to the object create an empty game object to post events on
        BaRoomAwareObj = new GameObject(this.gameObject.name + "_RoomAwareObj");
        //BaRoomAwareObj.transform.position = transform.position;
        //BoxCollider mCollider = BaRoomAwareObj.AddComponent<BoxCollider>();
        //mCollider.isTrigger = true;

        //BaRoomAwareObj.AddComponent<Rigidbody>();
        BaRoomAwareObj.AddComponent<AkGameObj>();
        //BaRoomAwareObj.AddComponent<AkRoomAwareObject>();
       
        BaRoomAwareObj.transform.parent = transform;
        BaRoomAwareObj.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

    }
}
