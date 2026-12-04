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
    public float sitHipHeight = 0.6f;
    private Vector3 bubbleOffset = new Vector3(0f, 2f, 0f);

    private Animator animator;
    private Alyssa.TutorialPanel orderBubble;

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

        ShowOrderBubble();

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
        Color oldColor = BubbleColor();
        irritation++;
        if (irritation >= 5) mood = "bad";
        else if (irritation >= 3) mood = "neutral";

        if (BubbleColor() != oldColor) ShowOrderBubble(); // redraw it in the new color
    }

    private void ShowOrderBubble()
    {
        if (orderBubble) orderBubble.Dismiss(true);

        Alyssa.TutorialPanel.PanelStyle style = new Alyssa.TutorialPanel.PanelStyle();
        style.accent = BubbleColor(); // border and title color

        orderBubble = Alyssa.TutorialPanel.Create("Order", new[] { order }, transform, bubbleOffset,
            false, 0f, 0.008f, style, null);
    }

    // red if very irritated, otherwise green / yellow / orange for good / neutral / bad mood
    private Color BubbleColor()
    {
        if (irritation >= 6) return new Color(0.95f, 0.2f, 0.2f);  // red
        if (mood == "bad") return new Color(1f, 0.45f, 0.25f);     // orange
        if (mood == "neutral") return new Color(1f, 0.82f, 0.2f);  // yellow
        return new Color(0.35f, 0.9f, 0.5f);                       // green
    }

    private void OnDestroy()
    {
        if (orderBubble) orderBubble.Dismiss(true);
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