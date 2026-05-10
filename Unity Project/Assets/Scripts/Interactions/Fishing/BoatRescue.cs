using UnityEngine;
using System.Collections;
public class BoatRescue : MonoBehaviour
{
    public Transform whale;
    public float speed = 5f;
    public float stopDistance = 8f;

    private bool hasArrived = false;
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public Transform exitPoint; // location where the boat disappears from
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (whale == null || hasArrived) return;

        transform.position = Vector3.MoveTowards(
            transform.position,
            whale.position,
            speed * Time.deltaTime
        );

        transform.LookAt(whale);

        float distance = Vector3.Distance(transform.position, whale.position);

        if (distance <= stopDistance)
        {
            hasArrived = true;
            // StartCoroutine(RescueSequence());
        }
    }
    /*
    System.Collections.IEnumerator RescueSequence()
    {
        Debug.Log("Boat arrived, starting rescue");

        yield return new WaitForSeconds(8f); // fake cutting time

        GameObject net = GameObject.FindWithTag("FishingNet");

        if (net != null)
            net.SetActive(false);

        Debug.Log("Whale freed!");

        whale.GetComponent<WhaleMovement>().ExitStuckState();

        // leave after rescue
        yield return StartCoroutine(LeaveArea());

    }
    */

    IEnumerator LeaveArea()
    {
        Debug.Log("Boat leaving...");

        if (exitPoint == null)
        {
            // fallback: just move away forward
            exitPoint = new GameObject("TempExit").transform;
            exitPoint.position = transform.position + transform.forward * 50f;
        }

        while (Vector3.Distance(transform.position, exitPoint.position) > 1f)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                exitPoint.position,
                speed * Time.deltaTime
            );

            yield return null;
        }

        Debug.Log("Boat exited scene");

        Destroy(gameObject); // dies
    }

}
