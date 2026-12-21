using System.Collections;
using Spine.Unity;
using UnityEngine;

public class VFXSpawner2 : MonoBehaviour
{
    public GameObject effect;
    public SkeletonDataAsset skeletonDataAsset;
    public float _TimeDel = 2.0f;
    private Vector3 rootPos = new Vector3(0, 0, 0);
    public Camera sceneCamera;
    private SpineAnimator baseSA;
    private string animName = null;

    [SerializeField] private float maxRayDistance = 10;

    [SerializeField] private LayerMask collidableLayers;

    private Ray ray;

    // Start is called before the first frame update
    private void Start()
    {
        ray = Camera.main.ScreenPointToRay(Input.mousePosition);
    }

    //// Update is called once per frame
    //void Update()
    //{
    //    if (Input.GetMouseButtonDown(0))
    //    {
    //        Ray ray = sceneCamera.ScreenPointToRay(Input.mousePosition);
    //        RaycastHit hit;
    //        if (Physics.Raycast(ray, out hit))
    //        {

    //            rootPos = hit.point;
    //            rootPos.y = 0f;
    //            StartCoroutine(IE_LoadSkeleton());
    //            GameObject fx = Instantiate(effect, rootPos, Quaternion.identity);
    //            Destroy(fx, _TimeDel);
    //            DestroySkeleton();
    //        }
    //    }

    //}

    private void OnMouseDown()
    {
        StartCoroutine(IE_LoadSkeleton());
        GameObject fx = Instantiate(effect);
        //Destroy(fx, _TimeDel);
        //DestroySkeleton();
    }

    public void DestroySkeleton()
    {
        Transform skeletonTrans = transform.Find("New Spine GameObject");
        if (!skeletonTrans) return;

        Destroy(skeletonTrans.gameObject, _TimeDel);
    }


    private IEnumerator IE_LoadSkeleton()
    {
        yield return new WaitForSeconds(0.01f);

        Vector3 localScale = new Vector3(0f, 0f, 0f);

        baseSA = new SpineAnimator(skeletonDataAsset, this.transform);
        baseSA.SetAnimation("idle");
        baseSA.setSkin(0);
        baseSA.SetLayerSortingOrder("Default", 1);
        baseSA.Reload();
        baseSA.skeletonAnimation.gameObject.transform.localScale = localScale;

        Vector3 pos = baseSA.skeletonAnimation.gameObject.transform.position;
        baseSA.skeletonAnimation.gameObject.transform.position = pos;
        animName = baseSA.skeletonAnimation.AnimationState.ToString();

        yield return new WaitForEndOfFrame();
    }


}
