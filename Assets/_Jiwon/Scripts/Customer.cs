using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class Customer : MonoBehaviour
{
    public float walkSpeed = 1.2f;
    public float turnSpeed = 360f; // degrees per second
    public float sitDownDuration = 1.2f;

    // set by CustomerSpawner when this customer is called in
    public float waitPostOrder;
    public float tip;
    public string mood;
    public int irritation;
    public string order;
    public float sitHipHeight = 0.6f; // hips height above the feet in the sitting animation (at scale 1)

    private Animator animator;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        animator.applyRootMotion = false;
    }

    public void GoToSeat(Transform[] route, CustomerSeat seat)
    {
        StartCoroutine(WalkAndSit(route, seat));
    }

    private IEnumerator WalkAndSit(Transform[] route, CustomerSeat seat)
    {
        animator.SetBool("Walking", true);
        foreach (Transform point in route) yield return WalkTo(point);
        foreach (Transform point in seat.approachPoints) yield return WalkTo(point);
        animator.SetBool("Walking", false);
        yield return SitDown(seat.transform);
    }

    private IEnumerator WalkTo(Transform target)
    {
        // compare a small distance instead of exact equality to avoid deadlock
        while (Vector3.Distance(transform.position, target.position) > 0.01f)
        {
            TurnTowards(target.position - transform.position);
            transform.position = Vector3.MoveTowards(transform.position, target.position, walkSpeed * Time.deltaTime);
            yield return null;
        }
    }

    private IEnumerator SitDown(Transform seat)
    {
        // turn to face the seat
        while (Quaternion.Angle(transform.rotation, FlatRotation(seat.forward)) > 1f)
        {
            TurnTowards(seat.forward);
            yield return null;
        }

        animator.SetTrigger("Sit");

        // slide onto the seat over time, so the animation doesn't have to be perfect
        Vector3 startPos = transform.position;
        // a bigger model sits with its hips higher, so lower it by the extra amount
        Vector3 seatPos = seat.position - Vector3.up * sitHipHeight * (transform.localScale.y - 1f);
        Quaternion startRot = transform.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / sitDownDuration)
        {
            float eased = Mathf.SmoothStep(0f, 1f, t);
            transform.position = Vector3.Lerp(startPos, seatPos, eased);
            transform.rotation = Quaternion.Slerp(startRot, seat.rotation, eased);
            yield return null;
        }
        transform.position = seatPos;
        transform.rotation = seat.rotation;

        // seated: start counting down waitPostOrder once per second
        InvokeRepeating(nameof(TickWaitPostOrder), 1f, 1f);
    }

    private void TickWaitPostOrder()
    {
        waitPostOrder -= 1f;
        if (waitPostOrder > 0f) return;

        // out of patience: stop counting, and get more irritated every 10 seconds
        waitPostOrder = 0f;
        CancelInvoke(nameof(TickWaitPostOrder));
        InvokeRepeating(nameof(AddIrritation), 10f, 10f);
    }

    private void AddIrritation()
    {
        irritation++;
        if (irritation >= 5) mood = "bad";
        else if (irritation >= 3) mood = "neutral";
    }

    private void TurnTowards(Vector3 direction)
    {
        if (Vector3.ProjectOnPlane(direction, Up).sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, FlatRotation(direction), turnSpeed * Time.deltaTime);
    }

    private Quaternion FlatRotation(Vector3 direction) =>
        Quaternion.LookRotation(Vector3.ProjectOnPlane(direction, Up), Up);

    private Vector3 Up => transform.parent ? transform.parent.up : Vector3.up;
}