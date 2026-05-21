using UnityEngine;

public class AutoNetCollider : MonoBehaviour
{
    /* This is a class to make sure that our fishing net actually has a collider */
    public DrapedNetVisual visual;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (visual == null)
            visual = GetComponent<DrapedNetVisual>();

        BoxCollider col = GetComponent<BoxCollider>();
        col.isTrigger = true;

        col.size = new Vector3(visual.width, 2f, visual.length);
        col.center = new Vector3(0, -1f, 0);
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
